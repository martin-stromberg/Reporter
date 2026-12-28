// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

import { describe, test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { createRequire } from "node:module";
import { fileURLToPath, pathToFileURL } from "node:url";
import path from "node:path";
import { satisfiesRange } from "./release-toolchain-semver.mjs";

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const require = createRequire(import.meta.url);

function loadReleaseConfig(resolveDryRun) {
  const previous = process.env.RESOLVE_DRY_RUN;
  process.env.RESOLVE_DRY_RUN = resolveDryRun;
  try {
    const configPath = require.resolve(path.join(repoRoot, "release.config.js"));
    delete require.cache[configPath];
    return require(configPath);
  } finally {
    if (previous === undefined) {
      delete process.env.RESOLVE_DRY_RUN;
    } else {
      process.env.RESOLVE_DRY_RUN = previous;
    }
  }
}

function pluginNames(config) {
  return config.plugins.map((entry) => (Array.isArray(entry) ? entry[0] : entry));
}

function readJson(relativePath) {
  return JSON.parse(readFileSync(path.join(repoRoot, relativePath), "utf8"));
}

describe("release.config.js plugin lists", () => {
  for (const dryRun of ["false", "true"]) {
    test(`contains no @semantic-release/npm with RESOLVE_DRY_RUN=${dryRun}`, () => {
      const config = loadReleaseConfig(dryRun);
      const names = pluginNames(config);
      assert.ok(
        !names.some((name) => name === "@semantic-release/npm" || name.includes("@semantic-release/npm")),
        `plugin list must not reference @semantic-release/npm, got: ${names.join(", ")}`
      );
    });
  }
});

describe("package.json shim configuration", () => {
  test("file: devDependency and $ override exist consistently", () => {
    const manifest = readJson("package.json");
    assert.equal(
      manifest.devDependencies?.["@semantic-release/npm"],
      "file:stubs/semantic-release-npm",
      "devDependency must anchor the repository shim via file:stubs/semantic-release-npm"
    );
    assert.equal(
      manifest.overrides?.["@semantic-release/npm"],
      "$@semantic-release/npm",
      "override must redirect the transitive dependency to the root shim"
    );
  });
});

describe("package-lock.json", () => {
  test("contains no npm package or npm bundle chain at any nesting depth", () => {
    const lock = readJson("package-lock.json");
    const keys = Object.keys(lock.packages);
    const npmPaths = keys.filter((key) => /(^|\/)node_modules\/npm(\/|$)/.test(key));
    assert.deepEqual(
      npmPaths,
      [],
      "lockfile must not contain the npm package at any nesting depth, got: " + npmPaths.join(", ")
    );
    const bundledChain = keys.filter(
      (key) =>
        lock.packages[key].inBundle === true &&
        /(^|\/)node_modules\/(tar|glob|minimatch)$/.test(key)
    );
    assert.deepEqual(
      bundledChain,
      [],
      "no bundled tar/glob/minimatch copies may exist anywhere in the lockfile, got: " +
        bundledChain.join(", ")
    );
  });

  test("every @semantic-release/npm entry at any nesting depth is the repository shim link", () => {
    const lock = readJson("package-lock.json");
    const keys = Object.keys(lock.packages);
    const shimEntries = keys.filter((key) => /(^|\/)node_modules\/@semantic-release\/npm$/.test(key));
    assert.deepEqual(
      shimEntries,
      ["node_modules/@semantic-release/npm"],
      "exactly one root-level @semantic-release/npm entry must exist, got: " + shimEntries.join(", ")
    );
    for (const key of shimEntries) {
      const entry = lock.packages[key];
      assert.equal(entry.link, true, `${key} must be a link to the repository shim`);
      assert.equal(
        entry.resolved,
        "stubs/semantic-release-npm",
        `${key} must resolve to stubs/semantic-release-npm`
      );
    }
  });

  test("shim manifest version matches the lockfile and satisfies the semantic-release range", () => {
    const lock = readJson("package-lock.json");
    const shimManifest = readJson("stubs/semantic-release-npm/package.json");
    assert.equal(
      lock.packages["stubs/semantic-release-npm"]?.version,
      shimManifest.version,
      "lockfile shim version must match the real shim manifest stubs/semantic-release-npm/package.json"
    );
    const range =
      lock.packages["node_modules/semantic-release"]?.dependencies?.["@semantic-release/npm"];
    assert.ok(range, "lockfile must declare the @semantic-release/npm range of semantic-release");
    assert.ok(
      satisfiesRange(shimManifest.version, range),
      `shim version ${shimManifest.version} must satisfy the @semantic-release/npm range '${range}' ` +
        "declared by semantic-release — otherwise the substitution no longer matches the upstream dependency"
    );
  });
});

describe("release-toolchain-semver satisfiesRange", () => {
  const cases = [
    ["14.0.0-beta.2", "^14.0.0-beta.2", true],
    ["14.0.0-beta.3", "^14.0.0-beta.2", true],
    ["14.0.0", "^14.0.0-beta.2", true],
    ["14.5.0", "^14.0.0-beta.2", true],
    ["14.0.0-beta.1", "^14.0.0-beta.2", false],
    ["13.9.0", "^14.0.0-beta.2", false],
    ["15.0.0", "^14.0.0-beta.2", false],
    ["15.0.0-beta.1", "^14.0.0-beta.2", false],
    ["14.0.1-beta.1", "^14.0.0-beta.2", false],
    ["14.0.0-beta.2", "14.0.0-beta.2", true],
    ["14.0.0-beta.3", "14.0.0-beta.2", false]
  ];
  for (const [version, range, expected] of cases) {
    test(`${version} ${expected ? "satisfies" : "does not satisfy"} ${range}`, () => {
      assert.equal(satisfiesRange(version, range), expected);
    });
  }

  test("throws on unsupported range types to force manual review", () => {
    assert.throws(() => satisfiesRange("14.0.0", ">=14.0.0 <15.0.0"), /unsupported range type/);
  });
});

describe("shim fail-fast behavior", () => {
  test("exports the four plugin entry points, each throwing a descriptive error", async () => {
    const shim = await import(
      pathToFileURL(path.join(repoRoot, "stubs", "semantic-release-npm", "index.js")).href
    );
    for (const step of ["verifyConditions", "prepare", "publish", "addChannel"]) {
      assert.equal(typeof shim[step], "function", `${step} must be exported as a function`);
      assert.throws(
        () => shim[step](),
        /fail-fast shim/,
        `${step} must throw a descriptive fail-fast error`
      );
    }
  });
});
