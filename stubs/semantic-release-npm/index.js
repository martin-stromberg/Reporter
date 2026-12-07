// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

function failFast(step) {
  throw new Error(
    `@semantic-release/npm step "${step}" was invoked, but this package is an intentional ` +
    "repository-internal fail-fast shim (stubs/semantic-release-npm) replacing the upstream " +
    "plugin to remove its vulnerable npm/tar/glob/minimatch dependency chain. The plugin must " +
    "never be loaded or executed in this repository. Check the semantic-release plugin " +
    "configuration and see docs/help/release-management/ablauf-technisch.md."
  );
}

export function verifyConditions() {
  failFast("verifyConditions");
}

export function prepare() {
  failFast("prepare");
}

export function publish() {
  failFast("publish");
}

export function addChannel() {
  failFast("addChannel");
}
