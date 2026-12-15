export const meta = {
  name: 'night-slices',
  description: 'Run ReelNest dev-flow slices unattended, a whole milestone at a time: plan, slice-new, implement, gate, two reviewers, close, commit; stop on a block. Arguments: M5 [max slices] [branch], all, or probe',
  whenToUse: 'Run a milestone unattended: /night-slices M5 [max slices] [branch], all (every milestone) or probe (check the hooks only); a bare /night-slices starts nothing. /night runs the same workflow and also checks that the milestone was prepared (/night-prep) and writes the morning report. See .dev-flow/night-run-entry-points.md',
  phases: [
    { title: 'Start', detail: 'nightctl start: clean tree, night branch, warnings baseline, night mode on' },
    { title: 'Slices', detail: 'per slice: plan, slice-new, implement, gate, review, close, commit' },
    { title: 'Finish', detail: 'nightctl finish: night mode off' },
  ],
}

// args: { milestone?, maxSlices?, maxTries?, branch?, probe? } from /night, or the words typed after
// /night-slices, in any order: "M5 3 night/m5" (milestone, max slices, branch), "all 4" (every milestone in
// the roadmap's order) or "probe". Typed words must name a milestone, "all" or "probe", so a bare
// /night-slices never starts a run.
// The same flow as scripts/night/night.ps1; keep the two in step (.dev-flow/README.md, "Night run").
const ARGS = (() => {
  if (args && typeof args === 'object' && !Array.isArray(args)) return args
  const words = Array.isArray(args) ? args.map(String) : String(args || '').split(/\s+/).filter(Boolean)
  const parsed = { typed: true }
  for (const w of words) {
    if (/^probe$/i.test(w)) parsed.probe = true
    else if (/^all$/i.test(w)) parsed.all = true
    else if (/^M\d+$/i.test(w)) parsed.milestone = w.toUpperCase()
    else if (/^\d+$/.test(w)) parsed.maxSlices = Number(w)
    else parsed.branch = w
  }
  return parsed
})()
if (ARGS.typed && !ARGS.probe && !ARGS.milestone && !ARGS.all) {
  return { stopped: 'nothing started: give a milestone (/night-slices M5), "all" or "probe"; /night also checks the tree and the milestone\'s prep first', argsReceived: args === undefined ? null : args }
}
const MILESTONE = ARGS.milestone || ''
const MAX_SLICES = ARGS.maxSlices || (MILESTONE ? 12 : 4)
const MAX_TRIES = ARGS.maxTries || 3
const BRANCH = ARGS.branch || ''

const NIGHT = 'This is a night run: nobody is at the keyboard. Follow .claude/autonomous.md in place of asking the owner. ' +
  'The runner owns git: never commit, switch branches, merge or push.'
const CTL = 'pwsh -NoProfile -File scripts/night/nightctl.ps1'

const CTL_RESULT = {
  type: 'object',
  properties: {
    ok: { type: 'boolean' }, message: { type: 'string' }, branch: { type: 'string' }, sha: { type: 'string' },
    parked: { type: 'string' }, green: { type: 'boolean' }, warnings: { type: 'number' }, summary: { type: 'string' },
    web: { type: 'string' }, docker: { type: 'string' }, blocked: { type: 'boolean' }, order: { type: 'string' },
    openFolders: { type: 'array', items: { type: 'string' } },
    candidates: {
      type: 'array',
      items: {
        type: 'object',
        properties: {
          milestone: { type: 'string' }, id: { type: 'string' }, slice: { type: 'string' }, status: { type: 'string' },
          text: { type: 'string' }, planned: { type: 'boolean' },
        },
      },
    },
  },
  required: ['ok'],
}
const NEXT = {
  type: 'object',
  properties: {
    action: { type: 'string', enum: ['new', 'continue', 'none', 'blocked'] },
    id: { type: 'string', description: 'roadmap id, e.g. FILE-11' },
    slice: { type: 'string', description: 'slice id (folder name), e.g. download-log-lines' },
    milestone: { type: 'string' },
    risk: { type: 'string', enum: ['low', 'high'], description: 'low only for a slice that changes docs, settings files or names' },
    reason: { type: 'string' },
  },
  required: ['action', 'reason'],
}
const STEP = {
  type: 'object',
  properties: {
    blocked: { type: 'boolean', description: 'true if you wrote .claude/night/BLOCKED.md' },
    summary: { type: 'string', description: 'what you did, in two or three sentences' },
    openManualChecks: { type: 'array', items: { type: 'string' } },
  },
  required: ['blocked', 'summary'],
}
// slice-close also says which reviewers' notes it kept: the reviewers wrote theirs before close, and some
// stop being true once close has updated the docs.
const CLOSE = {
  type: 'object',
  properties: {
    ...STEP.properties,
    notesKept: { type: 'array', items: { type: 'string' }, description: "the reviewers' notes you recorded under Notes in slice.md, as written there; none if you dropped them all" },
  },
  required: ['blocked', 'summary', 'notesKept'],
}
const REVIEW = {
  type: 'object',
  properties: {
    pass: { type: 'boolean' },
    findings: { type: 'array', items: { type: 'string' }, description: 'must-fix: file:line, what is wrong, what to do' },
    notes: { type: 'array', items: { type: 'string' }, description: 'non-blocking notes for the owner' },
  },
  required: ['pass', 'findings'],
}

// Routine steps: one command, so the cheapest model with a narrow agent (cost notes 2 and 4).
const ctl = (verb, label, phase) => agent(
  `Run exactly this command from the repository root and return the JSON object on its last line of output, unchanged:\n${CTL} ${verb}\nDo nothing else.`,
  { schema: CTL_RESULT, label, phase, effort: 'low', model: 'haiku', agentType: 'night-runner' })

// A red gate after close is run once more before the slice is parked: one flaky test must not end the night (cost note 1).
// nightctl gate reuses the last green result while nothing but docs changed, so the builder's own gate, its
// Stop hook, the runner's gate after implement and the gate after close cost one full run per slice; only a
// close that touched code runs it again. A red result is never reused, so the second try here is a real one.
const gateTwice = async (label) => {
  let gate = await ctl('gate', label, 'Slices')
  if (!gate || !gate.green) {
    log(`${label}: red, running the gate once more (the red output is kept in .claude/night/gate-red-*.txt)`)
    gate = await ctl('gate', `${label}, again`, 'Slices')
  }
  return gate
}

// Probe: check that the night agents' frontmatter hooks run in this flow, and touch nothing else (no branch,
// no night mode). scripts/night/test-hooks.ps1 -Live and "/night probe" use it.
if (ARGS.probe) {
  phase('Start')
  const SEEN = { type: 'object', properties: { ok: { type: 'boolean' }, seen: { type: 'array', items: { type: 'string' } } }, required: ['ok'] }
  const run = (flag) => `Run exactly this command from the repository root and return the JSON object on its last line of output, unchanged:\npwsh -NoProfile -File scripts/night/hook-probe.ps1 ${flag}\nDo nothing else.`
  await agent(run('-Reset'), { schema: SEEN, label: 'probe reset', phase: 'Start', effort: 'low', model: 'haiku', agentType: 'night-runner' })
  const answer = await agent('Run this Bash command and return its output: echo probe',
    { label: 'night-hook-probe', phase: 'Start', effort: 'low', model: 'haiku', agentType: 'night-hook-probe' })
  const report = await agent(run('-Report'), { schema: SEEN, label: 'probe report', phase: 'Start', effort: 'low', model: 'haiku', agentType: 'night-runner' })
  const seen = (report && report.seen) || []
  const expected = ['PreToolUse', 'Stop']
  return { probe: true, argsReceived: { type: Array.isArray(args) ? 'array' : typeof args, value: args === undefined ? null : args },
    answer, seen, expected, ok: expected.every(e => seen.includes(e)) }
}

phase('Start')
const start = await ctl(`start${BRANCH ? ` -Branch ${BRANCH}` : ''}${MILESTONE ? ` -Milestone ${MILESTONE}` : ''}`, 'start', 'Start')
if (!start || !start.ok) return { stopped: 'start failed', message: start && start.message }
log(`Night run on ${start.branch} at ${start.sha}: ${MILESTONE ? `milestone ${MILESTONE}, ` : ''}up to ${MAX_SLICES} slices, ${MAX_TRIES} tries each.`)

const done = []
let stopped = `reached ${MAX_SLICES} slices`

const park = async (id, why) => {
  const parked = await ctl(`fail -Slice ${id} -Reason "${why.replace(/"/g, "'")}"`, `park ${id}`, 'Slices')
  stopped = `${id}: ${why}${parked && parked.parked ? ` (attempt on ${parked.parked})` : ''}`
  log(`Stopped at ${stopped}`)
}

phase('Slices')
for (let n = 1; n <= MAX_SLICES; n++) {
  // Plan: nightctl lists the open rows (no tokens spent reading the roadmap); the obvious cases need no planner.
  const list = await ctl(`next${MILESTONE ? ` -Milestone ${MILESTONE}` : ''}`, `next ${n}`, 'Slices')
  if (!list || !list.ok) { stopped = `nightctl next failed: ${list && list.message}`; break }
  if (list.blocked) { stopped = 'BLOCKED.md exists'; break }
  const rows = list.candidates || []
  const folders = list.openFolders || []
  let next
  if (!folders.length && !rows.length) {
    stopped = MILESTONE ? `${MILESTONE} done` : 'no open roadmap row'
    break
  } else if (folders.length === 1) {
    const row = rows.find(r => r.slice === folders[0]) || {}
    next = { action: 'continue', slice: folders[0], id: row.id || folders[0], milestone: row.milestone || MILESTONE, risk: 'high', reason: 'open slice folder' }
  } else {
    next = await agent(
      `You are the night run's planner. Change no files.
These are the open slice folders and the roadmap rows still open${MILESTONE ? ` in milestone ${MILESTONE}` : ''}, with the roadmap's intro (its suggested order), as listed by nightctl:
${JSON.stringify({ openFolders: folders, candidates: rows, order: list.order })}
- More than one open folder: action "blocked" (only one slice is open at a time).
- Otherwise pick the first row, in the intro's order and then the table's, whose dependencies (named in its text: "after X", "needs X") are done. A dependency is done when it is not among these rows; when a dependency outside these rows is unclear, grep .dev-flow/roadmap.md for its id. Action "new".
- A row that says to "shape first", "decide" or "spike first" without the answer is still fine to pick: slice-new will block if the docs don't answer it.
- Nothing eligible: action "${MILESTONE ? 'blocked' : 'none'}", with the reason.
- risk "low" only for a slice that changes docs, settings files or names; otherwise "high".`,
      { schema: NEXT, label: `plan ${n}`, phase: 'Slices', effort: 'low', model: 'sonnet', agentType: 'night-planner' })
  }
  if (!next || next.action === 'none' || next.action === 'blocked') {
    stopped = next ? `planner: ${next.action} - ${next.reason}` : 'planner failed'
    break
  }
  const id = next.slice
  const row = rows.find(r => r.slice === id)
  const added = row ? row.planned === false : false
  log(`Slice ${n}: ${next.action} ${next.id} ${id} (${next.milestone}, risk ${next.risk || 'high'})${added ? ' [added overnight]' : ''} - ${next.reason}`)

  if (next.action === 'new') {
    const shaped = await agent(
      `${NIGHT}\nRead .claude/skills/slice-new/SKILL.md and follow it for slice ${id} (roadmap ${next.id}), including its "Night run" section.`,
      { schema: STEP, label: `slice-new ${id}`, phase: 'Slices', effort: 'high', model: 'opus', agentType: 'night-builder' })
    if (!shaped || shaped.blocked) { await park(id, 'blocked in slice-new'); break }
  }

  let passed = false, feedback = '', earlier = '', notes = [], tries = 0, stoppedIn = ''
  for (let t = 1; t <= MAX_TRIES && !passed; t++) {
    tries = t
    const built = await agent(
      `${NIGHT}\nRead .claude/skills/slice-implement/SKILL.md and follow it with argument "all" for the open slice ${id}, including its "Night run" section.` +
      (feedback ? `\nFirst fix every one of these findings from the last gate or review:\n${feedback}` : '') +
      `\nBefore you finish, run: ${CTL} gate (allow it 10 minutes). It must report green.`,
      { schema: STEP, label: `implement ${id} #${t}`, phase: 'Slices', effort: 'medium',
        model: next.risk === 'low' && t === 1 ? 'sonnet' : 'opus', agentType: 'night-builder' })
    if (!built) { stoppedIn = `the implement agent gave no result on try ${t}`; break }
    if (built.blocked) { stoppedIn = 'blocked in slice-implement'; break }

    const gate = await ctl('gate', `gate ${id} #${t}`, 'Slices')
    if (!gate || !gate.green) {
      feedback = `The runner's gate failed (no new backend warning, dotnet test green, and when ReelNest.Web changed, ng build and ng test green):\n${gate ? gate.summary : 'no result'}\nFull output: .claude/night/gate.txt`
      log(`${id} #${t}: gate red`)
      continue
    }

    // Two reviewers with different lenses; the slice passes only if both pass. A retry review checks the
    // earlier findings and the code changed for them, not the whole slice again (cost note 7).
    const lenses = [
      { model: 'opus', text: 'correctness: bugs, missed edge and failure cases, races (lessons: read and write a rule in one transaction), examples in slice.md not really covered, tests bent to pass or calling YouTube' },
      { model: 'sonnet', text: 'scope and conventions: matches slice.md (goal, out of scope, approach, manual check) and CLAUDE.md (module boundaries through Contracts, yt-dlp only through YtDlp/OsService with ShellQuote for user input, parsing in plain classes tested on fixtures, one DbContext per module, the frontend patterns: bottom bar portal, *Session services, SearchStream, formatting.ts), docs/dev/reference.md and docs/user/using.md updated when endpoints or screens changed' },
    ]
    const reviews = await parallel(lenses.map((lens, i) => () => agent(
      `You are a night-run reviewer for slice ${id}. Change no files. The build and tests are green; don't rerun them.
Review the uncommitted change against .dev-flow/slices/${id}/slice.md. Start from .claude/night/diff.patch, which holds the change including the untracked files.
Your lens: ${lens.text}.${earlier}
pass is false only for findings that must be fixed before the slice closes; put nits in notes.`,
      { schema: REVIEW, label: `review ${id} #${t}.${i + 1}`, phase: 'Slices', effort: 'high', model: lens.model, agentType: 'night-reviewer' })))
    const valid = reviews.filter(Boolean)
    const must = valid.flatMap(r => r.findings || [])
    notes = valid.flatMap(r => r.notes || [])
    if (valid.length === lenses.length && valid.every(r => r.pass) && must.length === 0) {
      passed = true
    } else {
      feedback = must.length ? must.map(f => `- ${f}`).join('\n') : '- A reviewer did not answer; check the slice against slice.md again.'
      log(`${id} #${t}: review FAIL, ${must.length} findings`)
      if (must.length) earlier = `\nAn earlier review failed with the findings below. Check that each is fixed and review the code changed to fix them; do not review the rest again.\n${feedback}`
    }
  }
  if (!passed) { await park(id, stoppedIn || `not green and reviewed after ${tries} tries`); break }

  const closed = await agent(
    `${NIGHT}\nRead .claude/skills/slice-close/SKILL.md and follow it for slice ${id}, including its "Night run" section (write the commit message to .claude/night/commit-msg.txt; do not commit).` +
    (notes.length ? `\nReviewers' notes for the owner; record the ones still true under Notes in slice.md before archiving, and return those, as recorded, in notesKept:\n${notes.map(x => `- ${x}`).join('\n')}` : ''),
    { schema: CLOSE, label: `slice-close ${id}`, phase: 'Slices', effort: 'medium', model: 'sonnet', agentType: 'night-builder' })
  if (!closed || closed.blocked) { await park(id, 'blocked in slice-close'); break }

  const gate = await gateTwice(`gate ${id} after close`)
  if (!gate || !gate.green) { await park(id, 'red after slice-close, twice'); break }
  const commit = await ctl(`commit -Slice ${id}`, `commit ${id}`, 'Slices')
  if (!commit || !commit.ok) { await park(id, `commit failed: ${commit && commit.message}`); break }

  done.push({ id: next.id, slice: id, milestone: next.milestone, addedOvernight: added, sha: commit.sha, tries, web: gate.web, docker: gate.docker, openManualChecks: closed.openManualChecks || [], notes: closed.notesKept || [] })
  log(`${id} done as ${commit.sha}${added ? ' (added overnight: the owner reviews the decision that filed it)' : ''}`)
}

phase('Finish')
await ctl('finish', 'finish', 'Finish')
return { branch: start.branch, done, stopped }
