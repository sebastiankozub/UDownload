# Night run: how to start it, in short

Every way to start a night run, best first, with a sample command. The details, test results and flow diagrams are in [`night-run-entry-points.md`](night-run-entry-points.md).

- **⭐ `night.ps1` from a terminal (best for a real night).** It doesn't need an open session, it logs and caps the cost, and routine steps use no tokens.
  ```powershell
  pwsh scripts/night/night.ps1 -Milestone M5
  ```
- **⭐ `/night` typed in a desktop or CLI session (best when you're there to start it).** It checks the milestone was prepared with `/night-prep`, then writes the morning report. You can watch it in `/workflows` and resume it later.
  ```
  /night M5
  ```
- **`night.ps1` started by a session in the background.** It's the same run as from the terminal, and the session only waits for it. Ask the model to run it in the background, because a foreground command is stopped after 10 minutes.
  ```
  run pwsh scripts/night/night.ps1 -Milestone M5 in the background
  ```
- **`/night-slices` typed in a session.** It runs the bare workflow, without the preparation check or the report. Useful to cap the number of slices or pick the branch name.
  ```
  /night-slices M5 3 night/m5
  ```
- **`claude -p` from a terminal (headless workflow).** It runs the same workflow as `/night` with nobody to answer its questions, and you only see the final answer. The variable is required: without it the model fakes the workflow.
  ```powershell
  $env:CLAUDE_CODE_WORKFLOWS=1; claude -p "/night M5"
  ```
- **A request in words in a session.** The model starts `night-slices` through the Skill or Workflow tool; it can't start `/night` itself. It's the same as typing `/night-slices`.
  ```
  run the night slices for M5
  ```
- **A desktop scheduled task (Scheduled, in the sidebar).** It opens a new session at the set time and sends the prompt. Not tested yet.
  ```
  prompt: /night M5
  ```
- **Windows Task Scheduler running `night.ps1`.** This is the unattended terminal method on a timer. Not tested yet, but it starts the same script.
  ```powershell
  pwsh -File E:\repos\udownload\scripts\night\night.ps1 -Milestone M5 -Until 07:00
  ```
- **Hook check only (changes nothing).** Run it after a Claude Code update to confirm the guard and stop gate still fire.
  ```powershell
  pwsh scripts/night/test-hooks.ps1 -Live
  ```
- **Not suited: a cloud `/schedule` task.** It runs in the cloud, not on this machine with Docker and the cookies the run needs.
