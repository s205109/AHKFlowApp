- Task 1, replace the rule and the terms: done at 754e3542. Tests: the line, run as committed, follows a live task and stops at both end markers. Deferrals: none.
- Task 2, delete the script and its Suite: done at c3fa4d86. Tests: pass. Deferrals: none.
- Simplify: nothing to simplify. The branch adds no code.
- Verify: the two "Gate Mode with a change" cases and the RunFrontend Suite are green. The citation check reports no problem.
- Document: CLAUDE.md, CONTEXT.md, ADR 0014 and testing-workflow.md updated, boxes ticked. The progress lines of item 236 are on the branch of pull request 520.
- Gate green at 13578f70.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
Outside review at 484ec348, 1 required finding: the line in .claude/CLAUDE.md stops at any line that starts with [killed or [exited with code. With '[killed processes] 0' in the output it stops before the run ends.
```

**Recovery task:** Task 3: match the whole end marker, in .claude/CLAUDE.md and in the pull request text


- Task 3, match the whole end marker: done at 1b34128c. Tests: the line, run as committed on live files, shows "[killed processes] 0" and stops only at "[exited with code 0]", "[killed]" and a negative exit code. The old line stopped at the first of these texts. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: exemption 1, only an agent rule changed. The probe above stands in for a test.
- Document: CLAUDE.md is the document. The pull request text gets the same line.
- Gate green at 5ad370b9.
