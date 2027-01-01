# Plan 278: progress

- Task 1: done in `9cd70c65`. Tests: no new test. Three waits changed, in `HotkeysPageTests` and `HotstringsPageTests`. With the
  old wait in the helper, the two tests with the limit failed, with 675 and 686 reads. With the new wait they pass. All 1486 UI
  tests passed. An app whose phone list does not load failed all three tests. An app whose table count becomes wrong failed the two
  tests with the limit. Different from the plan: the limit has a reason in its failure message, and the variable of the phone
  count is called `countComponent`, because the test has a method `MobileCount()`. Left for later: nothing.
