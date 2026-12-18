// Read only the byte ranges needed for a small district. No SDK, account or tile server.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class Atlas {
  const string DetailHost="overturemaps-extras-us-west-2.s3.us-west-2.amazonaws.com";
  const string Bucket="https://"+DetailHost+"/";
  static readonly HashSet<string> SurveyLayers=new HashSet<string>{"building","building_part"};
  static readonly HashSet<string> SurveyKeys=new HashSet<string>{"id","building_id","@name","names","class","subtype","@geometry_source","@height_source","height","min_height","num_floors","level","roof_height","roof_shape","roof_direction","has_parts","is_underground","sources"};
  string detailMode="off"; J districtCatalog;
  sealed class SurveyDownloads {
   public string release,url,err;
   public List<Tile> tiles=new List<Tile>();
   public long ms;
  }
  sealed class SurveyBlob {
   Atlas owner;
   public string release,url;
   long leaves,leafSize,data,dataSize;
   byte[] rootDir;
   Dictionary<long,byte[]> leavesRead=new Dictionary<long,byte[]>();
   public SurveyBlob(Atlas a){
     owner=a;
     var listing=utf8.GetString(owner.Download(Bucket+"?list-type=2&prefix=tiles%2F&delimiter=%2F","Overture releases",98304));
     release=Regex.Matches(listing,@"<Prefix>tiles/([0-9]{4}-[0-9]{2}-[0-9]{2}\.[0-9]{1,2})/</Prefix>")
       .Cast<Match>().Select(m=>m.Groups[1].Value).OrderByDescending(x=>x,StringComparer.Ordinal).FirstOrDefault();
     Require(release!=null,"Building releases unavailable.");
     url=Bucket+"tiles/"+release+"/buildings.pmtiles";
     var b=Range(0,16384,"header");
     Require(System.Text.Encoding.ASCII.GetString(b,0,7)=="PMTiles"&&b[7]==3&&b[97]==2&&b[98]==2&&b[99]==1&&b[101]==Z,"Unsupported building archive format.");
     int pos=checked((int)BitConverter.ToInt64(b,8)),len=checked((int)BitConverter.ToInt64(b,16));
     Require(pos>=127&&len>0&&len<=b.Length-pos,"Invalid building archive root.");
     leaves=BitConverter.ToInt64(b,40);leafSize=BitConverter.ToInt64(b,48);
     data=BitConverter.ToInt64(b,56);dataSize=BitConverter.ToInt64(b,64);
     Require(leaves>0&&leafSize>0&&data>0&&dataSize>0,"Missing tile indexes.");
     rootDir=Inflate(b,pos,len,1400000);
   }
   byte[] Range(long offset,int length,string role){
     Require(offset>=0&&offset<=5000000000000L&&length>0&&length<=3200000,"Out of range building block.");
     byte[] body=owner.Download(url,"Overture "+role,length,offset);
     Require(body.Length==length,"Truncated building block.");return body;
   }
   static byte[] Inflate(byte[] buf,int p,int n,int limit){
     using(var zip=new GZipStream(new MemoryStream(buf,p,n,false),CompressionMode.Decompress))
     using(var output=new MemoryStream()){
       var tmp=new byte[16384];int k;
       while((k=zip.Read(tmp,0,tmp.Length))>0){
        Require(output.Length+k<=limit,"Compressed building data too large.");output.Write(tmp,0,k);
       }
       return output.ToArray();
     }
   }
   static long Key(int x,int y){
     long result=((1L<<(Z*2))-1)/3;
     for(int n=1<<(Z-1);n>0;n>>=1){
       int a=(x&n)==0?0:1,b=(y&n)==0?0:1;
       result+=(long)n*n*((3*a)^b);
       if(b==0){if(a!=0){x=n-1-x;y=n-1-y;}int t=x;x=y;y=t;}
     }
     return result;
   }
   public byte[] Read(int x,int y){
     long id=Key(x,y);
     var dir=rootDir;
     for(int step=0;step<4;step++){
       var r=new PB(dir);int count=r.Nat();
       Require(count>0&&count<=140000,"Invalid building archive directory.");
       long sum=0,begin=0;int k=-1,run=0;
       for(int i=0;i<count;i++){sum=checked(sum+(long)r.Var());if(sum<=id){k=i;begin=sum;}}
       if(k<0)return null;
       for(int i=0;i<count;i++){int v=r.Nat();if(i==k)run=v;}
       if(run>0&&id-begin>=run)return null;
       int[] sizes=new int[k+1];
       for(int i=0;i<count;i++){int v=r.Nat();if(i<=k)sizes[i]=v;}
       long pos=0;
       for(int i=0;i<=k;i++){
         long v=checked((long)r.Var());Require(v>0||i>0,"Invalid initial tile offset.");
         pos=v>0?v-1:checked(pos+sizes[i-1]);
       }
       int len=sizes[k];Require(len>0&&pos<=(run>0?dataSize:leafSize)-len,"Invalid tile offset.");
       if(run>0){
         var packed=Range(checked(data+pos),len,"buildings "+Z+"/"+x+"/"+y);
         return Inflate(packed,0,len,20000000);
       }
       lock(leavesRead)if(!leavesRead.TryGetValue(pos,out dir)){
         var packed=Range(checked(leaves+pos),len,"directory");
         dir=Inflate(packed,0,len,1500000);leavesRead.Add(pos,dir);
       }
     }
     throw new InvalidDataException("Too many building archive levels.");
   }
  }
  Task<SurveyDownloads> BeginSurvey(){
   if(detailMode=="off")return null;
   return Task.Run(delegate {
    var s=new SurveyDownloads();
    try{
     int x0=(int)Math.Floor((bbox.a+half)/span),x1=(int)Math.Floor((bbox.c+half)/span);
     int y0=(int)Math.Floor((half-bbox.d)/span),y1=(int)Math.Floor((half-bbox.b)/span);
     Require((x1-x0+1)*(y1-y0+1)<=9&&metresX*metresY<=9000000,"Large view. Select a district to load detailed landmarks.");
     var src=new SurveyBlob(this);s.release=src.release;s.url=src.url;int sum=0;
     int ny=y1-y0+1;
     var jobs=new Tile[(x1-x0+1)*ny];
     try{
       Parallel.For(0,jobs.Length,new ParallelOptions{MaxDegreeOfParallelism=3},ix=>{
        int i=x0+ix/ny,j=y0+ix%ny;
        var b=src.Read(i,j);if(b==null)return;
        lock(jobs){sum=checked(sum+b.Length);Require(sum<47000000,"Dense area. Select a smaller district.");}
        jobs[ix]=new Tile(i,j,Z,"",false){data=b};
       });
     }catch(AggregateException e){throw new InvalidDataException(e.Flatten().InnerExceptions[0].Message);}
     s.tiles.AddRange(jobs.Where(t=>t!=null));
    }catch(Exception e){
      if(!(e is InvalidDataException||e is IOException||e is ArgumentException||e is OverflowException||e is InvalidOperationException||e is System.Net.WebException))throw;
      s.err=Clean(e.Message,196);s.tiles.Clear();
    }
    s.ms=elapsed.ElapsedMilliseconds;return s;
   });
  }
  void FinishSurvey(Task<SurveyDownloads> request){
    if(request==null)return;
    var result=request.GetAwaiter().GetResult();
    var status=new J{{"mode",detailMode},{"release",result.release},{"tiles",result.tiles.Count},{"fetched_ms",result.ms},{"available",0},{"targets",0}};
    trace["landmark_status"]=status;
    try{
     if(!Blank(result.err)){status["reason"]=result.err;return;}
     if(result.tiles.Count==0){status["reason"]="No building coverage.";return;}
     var index=CreateCatalog(result,status);
     if(index!=null){
      districtCatalog=index;
      Cite("Overture Maps Foundation · Buildings "+result.release+" · © OpenStreetMap contributors · ODbL","https://docs.overturemaps.org/attribution/");
      trace["landmark_source"]=new J{{"archive",result.url},{"licence","https://docs.overturemaps.org/attribution/"},{"usage","Separate derived layer. Building and building_part MVT from the published archive. Quantized geometry, not a survey."}};
     }
    }catch(Exception e){
     if(!(e is IOException||e is InvalidDataException||e is ArgumentException||e is InvalidOperationException||e is OverflowException||e is FormatException))throw;
     status["reason"]="Building detail unavailable. "+Clean(e.Message,150);
    }
  }
 }
}
