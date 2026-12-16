// CI only. Load the published DSH provider, with no model, credentials or live profile.
import { strict as assert } from "node:assert";
import { createRequire } from "node:module";
import { join, resolve } from "node:path";
import { pathToFileURL } from "node:url";

const [, , packageRoot, ...projects] = process.argv;
assert.equal(projects.length, 3);
assert.ok(process.env.DSH_HOME);
assert.ok(process.env.DSH_AGENTS_HOME);
delete process.env.DSH_BUNDLED_SKILL_DIR;
const locate = createRequire(resolve(packageRoot, "package.json"));
const providerURL = pathToFileURL(locate.resolve("@deepseek-ai/dsh-skill-filesystem"));
const { FileSystemSkillProvider } = await import(providerURL);
const abort = new AbortController();
// Without a DSH virtual filesystem the provider reads ordinary local files.
const context = { get: () => undefined, logger: console };
const provider = new FileSystemSkillProvider(context, {
    signal: abort.signal,
    invalidate() {}
});

try {
    for (const [index, cwd] of projects.entries()) {
        const opts = { cwd, signal: abort.signal };
        const list = await provider.list(opts);
        const entries = list.candidates ?? list;
        for (const name of ["contour-to-3d", "contour-to-3d-lite"]) {
            const local = index === 2 && name === "contour-to-3d-lite";
            const candidates = entries.filter(item => item.name === name).sort((a, b) => a.rank - b.rank);
            assert.deepEqual(candidates.map(item => item.source),
                local ? ["project-dsh", "user-dsh"] : ["user-dsh"]);
            const skill = await provider.get(candidates[0], opts);
            assert.equal(skill.name, name);
            const root = local ? join(cwd, ".dsh") : process.env.DSH_HOME;
            assert.equal(resolve(candidates[0].locator.path), resolve(root, "skills", name, "SKILL.md"));
            console.log("PASS", index + 1, name, candidates[0].source);
        }
    }
} finally {
    abort.abort();
    await provider.dispose();
}
