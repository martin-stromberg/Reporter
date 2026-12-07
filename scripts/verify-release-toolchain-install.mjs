// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

// Verifies the real installed state after `npm ci`: the @semantic-release/npm shim must be
// installed in place of the upstream plugin and the vulnerable npm/tar/glob/minimatch bundle
// chain must be absent — at any nesting depth, independent of the hoisting layout.
// Exits non-zero with a clear message on any violation.

import { existsSync, readFileSync, realpathSync, readdirSync } from "node:fs";
import { execSync } from "node:child_process";
import { fileURLToPath } from "node:url";
import path from "node:path";
import { satisfiesRange } from "./release-toolchain-semver.mjs";

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");

const failures = [];

function check(condition, message) {
  if (condition) {
    console.log(`ok: ${message}`);
  } else {
    failures.push(message);
    console.error(`FAIL: ${message}`);
  }
}

const shimSourceDir = path.join(repoRoot, "stubs", "semantic-release-npm");
const shimSourceManifest = JSON.parse(
  readFileSync(path.join(shimSourceDir, "package.json"), "utf8")
);

const shimDir = path.join(repoRoot, "node_modules", "@semantic-release", "npm");
check(existsSync(shimDir), "node_modules/@semantic-release/npm is installed");

if (existsSync(shimDir)) {
  const shimManifestPath = path.join(shimDir, "package.json");
  const shimManifest = JSON.parse(readFileSync(shimManifestPath, "utf8"));
  check(
    shimManifest.private === true && shimManifest.license === "PolyForm-Noncommercial-1.0.0",
    "installed @semantic-release/npm is the repository-internal shim (private, PolyForm license)"
  );
  check(
    shimManifest.version === shimSourceManifest.version,
    `installed shim version matches stubs/semantic-release-npm/package.json ` +
      `(installed: ${shimManifest.version}, source: ${shimSourceManifest.version})`
  );
  const semanticReleaseManifestPath = path.join(
    repoRoot,
    "node_modules",
    "semantic-release",
    "package.json"
  );
  if (existsSync(semanticReleaseManifestPath)) {
    const semanticReleaseManifest = JSON.parse(readFileSync(semanticReleaseManifestPath, "utf8"));
    const range = semanticReleaseManifest.dependencies?.["@semantic-release/npm"];
    check(
      typeof range === "string" && satisfiesRange(shimManifest.version, range),
      `installed shim version ${shimManifest.version} satisfies the @semantic-release/npm range ` +
        `'${range}' declared by the installed semantic-release`
    );
  } else {
    failures.push("node_modules/semantic-release is not installed — cannot verify the shim range");
    console.error("FAIL: node_modules/semantic-release is not installed");
  }
  let linkTarget = null;
  try {
    linkTarget = realpathSync(shimDir);
  } catch {
    linkTarget = null;
  }
  check(
    linkTarget !== null && path.resolve(linkTarget) === path.resolve(realpathSync(shimSourceDir)),
    `node_modules/@semantic-release/npm resolves to stubs/semantic-release-npm (got: ${linkTarget})`
  );
}

// Layout-independent scan: walk the whole node_modules tree and flag the npm package at any
// nesting depth as well as every non-shimmed @semantic-release/npm copy. Symlinks are not
// followed, so the scan terminates and the shim link itself is inspected, not descended into.
const nodeModulesRoot = path.join(repoRoot, "node_modules");
const nestedNpmCopies = [];
const nonShimmedPluginCopies = [];
const shimRealpath = realpathSync(shimSourceDir);

function scanTree(directory, relativePath) {
  let entries;
  try {
    entries = readdirSync(directory, { withFileTypes: true });
  } catch {
    return;
  }
  for (const entry of entries) {
    if (entry.name === ".bin") {
      continue;
    }
    const childRelative = relativePath ? `${relativePath}/${entry.name}` : entry.name;
    const childPath = path.join(directory, entry.name);
    if (/(^|\/)node_modules\/npm$/.test(childRelative)) {
      nestedNpmCopies.push(childRelative);
      continue;
    }
    if (/(^|\/)node_modules\/@semantic-release\/npm$/.test(childRelative)) {
      let target = null;
      try {
        target = path.resolve(realpathSync(childPath));
      } catch {
        target = null;
      }
      if (target !== path.resolve(shimRealpath)) {
        nonShimmedPluginCopies.push(childRelative);
      }
      continue;
    }
    if (entry.isDirectory()) {
      scanTree(childPath, childRelative);
    }
  }
}

if (existsSync(nodeModulesRoot)) {
  scanTree(nodeModulesRoot, "node_modules");
}

check(
  nestedNpmCopies.length === 0,
  nestedNpmCopies.length === 0
    ? "no npm package copy exists at any nesting depth in node_modules"
    : `npm package copies found (including their bundled tar/glob/minimatch chain): ${nestedNpmCopies.join(", ")}`
);
check(
  nonShimmedPluginCopies.length === 0,
  nonShimmedPluginCopies.length === 0
    ? "every @semantic-release/npm copy at any nesting depth resolves to the repository shim"
    : `non-shimmed @semantic-release/npm copies found: ${nonShimmedPluginCopies.join(", ")}`
);

let lsOutput = "";
let lsExit = 0;
try {
  lsOutput = execSync("npm ls --all", {
    cwd: repoRoot,
    encoding: "utf8",
    stdio: ["ignore", "pipe", "pipe"]
  });
} catch (error) {
  lsExit = error.status ?? 1;
  lsOutput = `${error.stdout ?? ""}\n${error.stderr ?? ""}`;
}

check(lsExit === 0, `npm ls --all exits with 0 (got: ${lsExit})`);
check(!lsOutput.includes("ELSPROBLEMS"), "npm ls --all output contains no ELSPROBLEMS");
check(!/invalid/.test(lsOutput), "npm ls --all output contains no invalid entries");

if (failures.length > 0) {
  console.error(`\nrelease-toolchain install verification failed (${failures.length} problem(s)):`);
  for (const failure of failures) {
    console.error(` - ${failure}`);
  }
  process.exit(1);
}

console.log("\nrelease-toolchain install verification passed.");
