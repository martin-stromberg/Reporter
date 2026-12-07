// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

// Minimal semver comparison for the shim-version invariant: supports exact versions and
// caret ranges (including prerelease semantics as npm applies them). Anything else throws,
// forcing a manual review instead of silently accepting drift.

export function parseVersion(version) {
  const match = /^(\d+)\.(\d+)\.(\d+)(?:-([0-9A-Za-z.-]+))?(?:\+[0-9A-Za-z.-]+)?$/.exec(version);
  if (!match) {
    throw new Error(`unsupported version format: '${version}'`);
  }
  return {
    major: Number(match[1]),
    minor: Number(match[2]),
    patch: Number(match[3]),
    prerelease: match[4] ? match[4].split(".") : []
  };
}

function compareIdentifiers(a, b) {
  const aNumeric = /^\d+$/.test(a);
  const bNumeric = /^\d+$/.test(b);
  if (aNumeric && bNumeric) {
    return Number(a) - Number(b);
  }
  if (aNumeric) {
    return -1;
  }
  if (bNumeric) {
    return 1;
  }
  return a < b ? -1 : a > b ? 1 : 0;
}

export function compareVersions(a, b) {
  for (const field of ["major", "minor", "patch"]) {
    if (a[field] !== b[field]) {
      return a[field] - b[field];
    }
  }
  if (a.prerelease.length === 0 && b.prerelease.length === 0) {
    return 0;
  }
  if (a.prerelease.length === 0) {
    return 1;
  }
  if (b.prerelease.length === 0) {
    return -1;
  }
  const length = Math.max(a.prerelease.length, b.prerelease.length);
  for (let index = 0; index < length; index += 1) {
    if (index >= a.prerelease.length) {
      return -1;
    }
    if (index >= b.prerelease.length) {
      return 1;
    }
    const result = compareIdentifiers(a.prerelease[index], b.prerelease[index]);
    if (result !== 0) {
      return result;
    }
  }
  return 0;
}

export function satisfiesRange(version, range) {
  const parsed = parseVersion(version);
  const trimmed = range.trim();
  if (trimmed.startsWith("^")) {
    const base = parseVersion(trimmed.slice(1).trim());
    const upper = { major: 0, minor: 0, patch: 0, prerelease: [] };
    if (base.major > 0) {
      upper.major = base.major + 1;
    } else if (base.minor > 0) {
      upper.minor = base.minor + 1;
    } else {
      upper.patch = base.patch + 1;
    }
    if (compareVersions(parsed, base) < 0 || compareVersions(parsed, upper) >= 0) {
      return false;
    }
    // npm prerelease rule: a prerelease version only satisfies if its major.minor.patch
    // tuple matches the tuple of the range comparator that carries a prerelease.
    if (parsed.prerelease.length > 0) {
      if (base.prerelease.length === 0) {
        return false;
      }
      return (
        parsed.major === base.major && parsed.minor === base.minor && parsed.patch === base.patch
      );
    }
    return true;
  }
  if (/^\d+\.\d+\.\d+/.test(trimmed)) {
    return compareVersions(parsed, parseVersion(trimmed)) === 0;
  }
  throw new Error(
    `unsupported range type '${range}' — manual review of the shim-version invariant required`
  );
}
