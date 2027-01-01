# Plan 278: progress

- Task 1: done in `9cd70c65`. Tests: no new test. Three waits changed, in `HotkeysPageTests` and `HotstringsPageTests`. With the
  old wait in the helper, the two tests with the limit failed, with 675 and 686 reads. With the new wait they pass. All 1486 UI
  tests passed. An app whose phone list does not load failed all three tests. An app whose table count becomes wrong failed the two
  tests with the limit. Different from the plan: the limit has a reason in its failure message, and the variable of the phone
  count is called `countComponent`, because the test has a method `MobileCount()`. Left for later: nothing.
- Task 2: done in `a86015bc`. Tests: the load test had 0 failures in 556 runs with 16 copies at the same time. The Hotkeys test passed
  in 20 Coverage runs in a row on `531a499f`, and no other test failed in them. Different from the plan: the script starts the
  Coverage run as a process of its own. In the first start, the strict mode of the script reached the Coverage script and stopped
  its report. That run is not counted. Left for later: nothing.
- Simplify: nothing to simplify. The diff is one helper of 10 lines and three places that wait.
- Verify: no app code changed, so the UI tests are the proof. They fail on two broken apps, and they passed in all 20 Coverage runs.
- Document: the frontend `CLAUDE.md` has the rule, and all four boxes of the item are ticked.
