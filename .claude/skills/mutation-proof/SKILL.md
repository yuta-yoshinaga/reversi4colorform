---
name: mutation-proof
description: Prove a .NET test detects a targeted code change by running it once with a literal mutation and again after restoration.
allowed-tools: Read, Grep, Glob, Bash
argument-hint: "<file> <old-literal> <new-literal> -- <test command...>"
---

# Mutation Proof

Use this after adding a test that claims to cover a branch:

```bash
bash .claude/skills/mutation-proof/scripts/mutate.sh Reversi4colorForm/Model/MyReversi.cs 'if (this.getMasuStsEna(color, y, x) != 0) {' 'if (this.getMasuStsEna(color, y, x) == 0) {' -- scripts/test.sh --filter MoveFlipsEveryOtherColorBetweenOwnStones
```

Choose a mutation that breaks the behavior asserted by the test. The literal must match exactly once; zero or multiple matches abort. The script restores the original file before the second run and on interruption.

`PROVEN` means the mutated run failed and the restored run passed. `NOT PROVEN` means the test passed under mutation. `BROKEN BASELINE` means the restored test failed. VSTest failure lines (`  X Name [9ms]` or `  Failed Name [9 ms]`) are counted for the collateral failure warning. The script replaces bytes so the file encoding, BOM, and line endings remain intact.
