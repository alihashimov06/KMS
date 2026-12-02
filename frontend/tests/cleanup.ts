import { execFileSync } from "node:child_process";
export default function teardown() {
  execFileSync(
    "dotnet",
    [
      "run",
      "--no-build",
      "--project",
      "../backend/tests/KMS.BrowserFixture",
      "--",
      "cleanup",
    ],
    { stdio: "inherit" },
  );
}
