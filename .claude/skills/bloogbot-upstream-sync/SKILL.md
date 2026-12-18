---
name: bloogbot-upstream-sync
description: Land upstream BloogBot commits in the ornfelt fork, one commit at a time. First run guards every local customization behind the USE_CUSTOM_CHANGES preprocessor directive (toggleable per csproj, default on), strips the XML doc comments the fork added, and proves the solution builds with the directive both on and off. Every run adds the fork's `upstream` remote (https://github.com/DrewKestell/BloogBot) if it is missing and fetches it - never a pull - so recent upstream commits are always visible; later runs cherry-pick the next unprocessed commit from `upstream/main`, resolve conflicts against the guarded blocks, rebuild both configurations, and record the result in UPSTREAM_SYNC.md so the next run continues where this one stopped. Every upstream commit after the fork point has a ledger row (pending until looked at, in commit-date order, with its origin - upstream, fork or merge - its handling and any special handling or upstream bug flag), and upstream_info.txt names the upstream commit the fork is synced through; commits that came from forks are landed too, a merge is skipped only when it changes nothing, and the ledger can be rebuilt from the fork and `upstream/main`.
disable-model-invocation: true
argument-hint: "[empty means the next unprocessed commit, or: setup, status, fetch, rebuild, <commit-id>, skip <commit-id> <reason>, replay <commit-id>, abort, mirror <commit-id>, no-mirror <commit-id> <reason>]"
---

# Sync upstream BloogBot commits into the fork

`dev/cs/BloogBot` is a fork of `DrewKestell/BloogBot`. It carries a large set of local gameplay
customizations on top of the shared history - a rewritten grind loop, battleground and arena queue
states, wander-node navigation, corpse-retrieval changes and a pile of waypoint blacklists. Upstream
keeps moving; this skill walks upstream's history forward from the fork point, **one commit at a
time**, and lands each commit in the fork while keeping the local customizations working.

- **Commits from forks are landed too.** A commit that reached upstream's `main` only through a
  merge - from a contributor's fork or branch, like `a5e450a` (origin `fork`, see the ledger) - is
  landed under the same rules as one made on upstream's own line. Having come from a fork, or not
  being on upstream's first-parent line, is never a reason to skip one.
- **Merge commits are skipped only when they change nothing.** A merge whose
  `git -C "$FORK" show --remerge-diff <commit>` (cross-checked with `git show --cc <commit>`) is
  empty only joins its parents, which are rows of their own. A merge that resolved a conflict in
  code, or changed anything beyond its parents, is landed like any other commit - see "Merge
  commits" under step 1 of "Landing a commit".

This is the **BloogBot tree**. It has nothing to do with `ameisenbotx-upstream-sync`, with
`wow-client-upstream-sync`, with the `wc_clean_new` ports, with `libwow`, or with any of the
`cpp-csharp-*` server ports. Different source, different target, different rules. Do not apply any
`.claude/rules/wc-clean-new-*.md` file here - none of them apply to this tree.

## Running on the net9-port branch

The fork has two long-lived branches that both take upstream commits:

| Branch | Tree | Ledger |
| --- | --- | --- |
| `main` | .NET Framework 4.8, old-style csproj, `BloogBot.sln`, MSBuild | its own `UPSTREAM_SYNC.md` / `upstream_info.txt` |
| `net9-port` | .NET 9 replica of `main`, branched from it at `3fa79c9` (2026-09-22); SDK-style projects, `BloogBot_net9.sln`, `dotnet build` - see `.claude/skills/bloogbot-net9-port/SKILL.md` | its own `UPSTREAM_SYNC.md` / `upstream_info.txt` |

Each branch has its own folder (since 2026-12-15): `main` in `$code_root_dir/dev/cs/BloogBot`,
`net9-port` in `$code_root_dir/dev/cs/BloogBot_net9`, two clones of `ornfelt/BloogBot`. Neither
folder ever switches branches: `main`'s MSBuild build fails in a folder `dotnet build` has restored
(`project.assets.json` in `obj\`), and both builds write to `Bot\`.

Each branch carries its own copy of this skill. **This section only applies when `net9-port` is
checked out**, and it overrides the rest of the file wherever the two disagree. Everything below it
is kept as close to `main`'s copy as possible, so skill changes made on `main` still cherry-pick
here (the `FORK` / `$repo` paths are this copy's own: `dev/cs/BloogBot_net9`). Where the rest of the file says `main` as the branch being written to, read `net9-port`;
`upstream/main` and "upstream's `main`" still mean upstream.

### Branch and history

- **Pre-check.** `HEAD` must be `net9-port`. If it is anything else, stop and name the branch that is
  checked out. Never `git checkout` anything on the run's own: switching branches swaps the whole
  tree, the ledger and this skill, and `main` has its own folder. Phase 0 and the `commented` branch's
  "switch to `main`" rule never run here.
- **`main` is read as `origin/main`**, never as a local `main` branch (this clone's may be missing or
  far behind) and never from the `dev/cs/BloogBot` folder. Fetch it at the start of every run, next
  to the upstream fetch: `git -C "$FORK" fetch origin`. A landing on `main` that is not pushed yet
  is not visible here.
- **Source.** Upstream commits are cherry-picked from their **upstream sha**, exactly as on `main`.
  Never cherry-pick `main`'s landing commits or its `Record upstream ...` ledger commits, and never
  merge `main`, `origin/main`, `migrate-to-net9` or any commit of `main`'s (its rejoin `4ef1d3c`
  included) into `net9-port` - that would pull `main`'s .NET Framework-shaped landings and dozens of
  other commits in. Never merge `net9-port` into `main`. A skill-only commit from `main` may be
  cherry-picked here; if it also touches `UPSTREAM_SYNC.md` or `upstream_info.txt`, pick it with
  `-n` and `git restore --staged --worktree` those two before committing.
- **`main` is the reference resolution.** When `main` already landed the same upstream commit, read
  its row (`git show origin/main:UPSTREAM_SYNC.md`) and its landing commit (`git show <main sha>`) before
  resolving, and resolve the same way unless the port's shape forces a difference. The row's Notes
  say `main: <sha>` and either "same resolution as main" or exactly how it differs. Quick check for a
  pick that needed no port change: `git show <sha> | git patch-id --stable` of the net9 landing
  equals that of `main`'s landing. Compare with `main`'s, not upstream's: patch-id hashes the hunk's
  context lines, and a hunk next to a guard has the fork's `#if` / `#else` lines as context on both
  branches but not upstream (row 64: `main` and net9 `ef0c75f8`, upstream `20e649e1`). With no guard
  nearby it equals upstream's too (row 62). A hunk at a file's first lines has the port header in its
  context and matches neither (row 67). The proof that always holds is per file:
  `git diff --numstat <main landing> HEAD -- <files>` must show only this branch's port delta for each
  file - the same numbers as before the pick (`+2/-1` for a header-only replica). Status, conflicts, counts and
  build results are always this branch's own - never copied from `main`'s row.
- **Decisions made on `main` carry over.** A user answer, a mirror verdict or a fork-side follow-up
  `main` recorded for the row (row 70's upstream-only guard `3a49406`, for instance) applies here too
  without asking again, unless the port changes the situation. Redo a follow-up as a commit of its
  own with `main`'s subject. Handling follows `main`'s row; the Special handling entry says
  "as main row <n>" and quotes the user's words from `main`'s entry. An upstream flag `main` raised
  is re-checked against this branch's code and copied with "(also main #<n>)" if it holds. A flag
  that only bites this branch (port code, an API-map swap) belongs at `ornfelt/BloogBot` and says
  "net9-port only".
- **Order.** This branch may land a commit `main` has not landed yet; it is then decided on its own
  merits, and `main`'s later run can read this row as its reference.
- **Commit messages.** Upstream's subject verbatim - no `BloogBot_net9:` prefix on landing, mirror,
  follow-up or ledger commits. Every landing commit here carries the body line
  `Cherry-picked from upstream <full sha>.` even when the pick was clean: port transforms change the
  patch, so `patch-id` alone cannot find landings in a rebuild, and `--grep` can.
- **The rejoin point.** `git -C "$FORK" merge-base HEAD upstream/main` - `a9be5e8` (via the shared
  first rejoin `b5334a2`) until this branch rejoins on its own. `main`'s later rejoins are not in
  this history. The fork point `1d0057c` and the ledger's `1d0057c..upstream/main` walk are the same
  on both branches, so row numbers match `main`'s - still, look a commit up in `main`'s ledger by
  sha, not by number.
- **Rebuild.** A missing ledger is not setup mode here - offer `rebuild` instead. A match found only
  on `main` (`git log origin/main --not HEAD upstream/main`) is a reference, not a landing: the row stays
  `pending`. Compare "already in the code" modulo the port transforms below. Rows 1-61's landing
  commits are ancestors of `net9-port` through `3fa79c9` and stay valid.
- **`packages/`** at the repository root is the NuGet restore output of `main`'s .NET Framework
  builds (182 MB; `main`'s projects load DLLs from it by `HintPath` and import SQLite / MSTest build
  targets from it). This branch never reads it, and it belongs in `main`'s folder, not here.
  `.gitignore` ignores it here as on `main`
  (`/packages/`, added 2026-11-20). Never commit it. If it ever shows up as `?? packages/` again, the ignore rule was lost: restore the rule, do not
  stage the folder.

### What a hunk lands on

- **The port header.** Every ported `.cs` / `.xaml` / `.axaml` starts (after the UTF-8 BOM) with
  `// Ported from BloogBot/<repo-relative path> (.NET Framework 4.8 -> .NET 9). Replica - do not redesign.`
  (XAML: `<!-- Ported from BloogBot/<path> (.NET Framework 4.8 -> .NET 9, WPF shell). Replica - do not redesign. -->`).
  The leading `BloogBot/` is the repository directory. A file a pick **adds** gets the header in the
  pick's own commit (`git commit --amend --no-edit` after a clean pick, or before
  `cherry-pick --continue`): without it the net9 port skill treats the file as an unported original,
  and a regeneration of `UnportedOriginals.targets` would exclude it from compilation. Check:
  `for f in $(git show --diff-filter=A --name-only --format= HEAD -- '*.cs' '*.xaml' '*.axaml'); do head -1 "$f" | grep -q 'Ported from BloogBot/' || echo "MISSING HEADER: $f"; done`.
  A fork-only file keeps the header above the `#if USE_CUSTOM_CHANGES` that wraps the rest.
- **Conflicts away from the guards are conflicts with the port.** Step 4's "take upstream's side"
  never means `--theirs` for a whole file here. Keep the port material - the header line, an
  API-map swap with its one-line comment, a `PORT_STATUS.md` "Deviations from the original" entry,
  a net9-only fix (e.g. `Bot.cs`'s `if (player != null)` block) - and re-apply upstream's change on
  top of it. Say in Notes what was kept.
- **`#else` branches** hold upstream's code *as ported*: verbatim except for swaps the net9 port
  skill's API map forces. When upstream edits an `#else`, take its text and re-apply any swap that
  region already carries.
- **API map check, after every pick.** Code in the `BloogBot` project cannot name `BloogBot.UI` /
  `MainViewModel` (assembly cycle - use a type from this assembly, as `LogToFile` does),
  `BloogBot.Properties` does not exist, and `<array>.Reverse()` binds to the in-place
  `MemoryExtensions.Reverse(Span)` - use `Enumerable.Reverse(x)`. Scan:
  `git show HEAD | grep '^+' | grep -nE 'using BloogBot\.UI;|MainViewModel|BloogBot\.Properties|Properties\.(Settings|Resources)|\.Reverse\(\)|\.CodeBase|ConfigurationManager|AppDomain\.CreateDomain|Thread\.Abort|BinaryFormatter'`.
  Apply each swap per the API map with its comment, and add a `PORT_STATUS.md` Deviations row in the
  same commit. A green build does not prove this check ran.
- **Project files.** Every `.csproj` is SDK-style and globs every `.cs` under its directory, so an
  upstream csproj hunk never applies as written: resolve with `git checkout --ours -- <csproj>` and
  carry the intent over. A `<Compile Include>` needs nothing (an explicit duplicate fails with
  NETSDK1022) - confirm with `dotnet msbuild <proj> -nologo -getItem:Compile | Select-String <file>`.
  A `<Reference>` / `<HintPath>` / `packages.config` package becomes a `<PackageReference>` with a
  one-line comment, only when a landed `.cs` uses it (in-box packages are dropped, per the API map).
  `TargetFrameworkVersion` / toolset / platform edits are dropped - `Directory.Build.props` owns
  them. A new upstream project gets an SDK csproj modelled on `FrostMageBot/FrostMageBot.csproj` and
  `dotnet sln BloogBot_net9.sln add <csproj>`; otherwise `dotnet build` silently skips it.
  `BloogBot.sln` is deleted on this branch: an upstream hunk to it is a modify/delete (`DU`)
  conflict, resolved with `git rm BloogBot.sln`.
- **The toggle.** `Directory.Build.props` defines `USE_CUSTOM_CHANGES` for every `.csproj`
  (`UseCustomChanges`, default `true`, off with `-p:UseCustomChanges=false`); `Loader/Loader.vcxproj`
  keeps its own `CustomChangesDefine`. No csproj defines it, so "the five projects", the old-style
  placement rule and "add the same two groups to that project's csproj" do not apply - a new project
  inherits the symbol. In a csproj, `DefineConstants` may only be appended (`$(DefineConstants);X`),
  never assigned: an assignment silently wipes `USE_CUSTOM_CHANGES` and `UI_WPF` / `UI_AVALONIA`.
- **Files that are on disk but not built.** `BloogBot/UI/*.cs`, every `Properties/AssemblyInfo.cs`
  and the `Resources` / `Settings` designers are excluded by `UnportedOriginals.targets`;
  `App.config` / `app.config` and `packages.config` are tracked but unused. A hunk to one of them
  lands **as upstream wrote it** (the rejoin's tree-hash proof needs that), and its live counterpart
  is changed in the same commit:
  - `BloogBot/UI/MainViewModel.cs`, `CommandHandler.cs`, `BotService.cs` -> `BloogBot.UI.Core/<same>.cs`;
  - `BloogBot/UI/App.xaml(.cs)`, `MainWindow.xaml(.cs)` -> **both** `BloogBot.UI.Wpf/<same>.xaml(.cs)`
    and `BloogBot.UI.Avalonia/<same>.axaml(.cs)`, kept at parity;
  - an assembly attribute -> the csproj (`<InternalsVisibleTo Include>`, `<AssemblyAttribute>`);
  - a package -> a `<PackageReference>` as above.

  A new upstream file under `BloogBot/UI/` is ported into the right project with its header, and its
  original path is added to `UnportedOriginals.targets`. Notes say which live file carried the
  change; a commit whose only effect is on a file that is not built says so instead of citing a
  green build as proof. `botSettings.json` / `bootstrapperSettings.json` are live and hand-merge as
  on `main`; `README.md` and `.gitignore` are net9 rewrites - merge upstream's intent into them.
- **Native.** `Loader/dllmain.cpp` was rewritten from CLR hosting to `nethost` / `hostfxr`. A hunk
  in its replica parts (console setup, `MB()`, thread creation, the `#ifdef USE_CUSTOM_CHANGES`
  debugger wait) applies as usual; a hunk in CLR-hosting code is an **ask**, with a proposed
  `hostfxr` equivalent.
- **Recovering upstream's text.** A ported file's header names its original path (strip the leading
  `BloogBot/`). Use `git show <commit>:<original path>` and `main`'s landing for the same row;
  `git show 1d0057c:<path>` is fork-point .NET Framework text, for orientation only.
- **`POTENTIAL BUG FOUND` tags** (the port's own) survive every resolution. When an upstream commit
  fixes the code a tag describes, remove the tag and its `PORT_STATUS.md` row in the pick's commit.
  Sync-landed code gets ledger flags, not new tags.
- **Step 2 pre-read, additionally:** `git diff --numstat 3fa79c9 HEAD -- $(git show --name-only --format= <commit>)`
  (anything beyond `+2/-1` per file is port divergence beyond the header), the `PORT_STATUS.md`
  Deviations rows for those files, and whether the commit adds files, touches `BloogBot/UI/`, a
  project file, an unused file or `Loader/`. Predict those conflicts like guard conflicts.

### Building

`BloogBot.sln` does not exist here. The solution is `BloogBot_net9.sln` - 25 SDK-style managed
projects, no vcxproj - built with `dotnet` (.NET SDK 11.0.100 builds the `net9.0-windows` projects;
no `-p:Platform` is needed, the solution only has x86). This replaces "Build notes", Phase 0 step 6
and step 7. Every "both configurations", "both builds" and "the off-build" in this file means the
**four** managed builds below, all of which must exit 0. Run them in this order so `Bot\` ends on
the default (Wpf, on):

```powershell
$repo = "$env:code_root_dir\dev\cs\BloogBot_net9"
$sln  = "$repo\BloogBot_net9.sln"
dotnet build $sln -c Debug -p:Ui=Avalonia -p:UseCustomChanges=false -nologo -v:m; Write-Output "avalonia off exit=$LASTEXITCODE"
dotnet build $sln -c Debug -p:UseCustomChanges=false -nologo -v:m;               Write-Output "wpf off exit=$LASTEXITCODE"
dotnet build $sln -c Debug -p:Ui=Avalonia -nologo -v:m;                          Write-Output "avalonia on exit=$LASTEXITCODE"
dotnet build $sln -c Debug -nologo -v:m;                                         Write-Output "wpf on exit=$LASTEXITCODE"
```

- Judge each by `$LASTEXITCODE` and a grep for `error CS|error MSB|error NETSDK|error NU`; take the
  warning count from dotnet's `N Warning(s)` line. Compare with this branch's previous row, never
  with `main`'s MSBuild warning sets. Baseline (2026-11-20): Debug / Wpf / on = 0 errors, 35
  warnings.
- **Define proof** - run it when a commit touches a `.csproj`, `Directory.Build.props` / `.targets`,
  `UnportedOriginals.targets`, `BloogBot_net9.sln` or `Loader.vcxproj`, or adds a project.
  Evaluation only, it builds nothing (`-getProperty` refuses a `.sln`, hence the loop):

  ```powershell
  cd "$env:code_root_dir\dev\cs\BloogBot_net9"
  $projs = dotnet sln BloogBot_net9.sln list | Select-String '\.csproj$' | ForEach-Object { $_.Line.Trim() }
  foreach ($p in $projs) {
    $on  = dotnet msbuild $p -nologo -p:Configuration=Debug -getProperty:DefineConstants
    $off = dotnet msbuild $p -nologo -p:Configuration=Debug -p:UseCustomChanges=false -getProperty:DefineConstants
    if ($on -notmatch 'USE_CUSTOM_CHANGES' -or $off -match 'USE_CUSTOM_CHANGES') { Write-Output "FLIP FAILED: $p" }
  }
  ```

  No `FLIP FAILED` line means all 25 define it when on and none when off.
- **Native projects** are not in the solution, so no managed build compiles them. Only when a commit
  touches `Loader/`, `FastCall/`, `Navigation/` or `NavigationTests/`, build that project with the
  full MSBuild path (it is not on `PATH`) and `-p:PlatformToolset=v145` (VS 18 ships only `v145`;
  the vcxproj files are not edited). Loader carries the C++ guard, so build it off and then on:

  ```powershell
  $msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
  & $msbuild "$repo\Loader\Loader.vcxproj" -p:Configuration=Debug -p:Platform=Win32 -p:PlatformToolset=v145 -p:UseCustomChanges=false -v:m -nologo; Write-Output "loader off exit=$LASTEXITCODE"
  & $msbuild "$repo\Loader\Loader.vcxproj" -p:Configuration=Debug -p:Platform=Win32 -p:PlatformToolset=v145 -v:m -nologo; Write-Output "loader on exit=$LASTEXITCODE"
  ```

  Loader also needs the .NET 9 win-x86 host pack (`C:\Program Files\dotnet\packs\Microsoft.NETCore.App.Host.win-x86\9.*`).
- **Packages** are `PackageReference`; `dotnet build` restores them (`dotnet restore BloogBot_net9.sln`
  if one is ever wanted on its own). `nuget restore BloogBot.sln` does not apply here.
- **Doc comments.** No project generates documentation, so CS1587 / CS1570 never appear and their
  absence proves nothing. The check is the Verification grep, which excludes `Fasm.NET/`: its 36
  `///` lines are the port's own managed FASM shim and are never stripped.
- **Guard counts** are code-only, `git grep -c USE_CUSTOM_CHANGES -- ':!*.md'`, compared with this
  branch's previous row: 24 files / 78 lines at the start (2026-11-20; `Directory.Build.props`
  replaces `main`'s csproj toggles). The guarded-file list for steps 2 and 6 is
  `git grep -l USE_CUSTOM_CHANGES -- '*.cs' '*.cpp'`.

### This branch's ledger

- **Header.** It names the `upstream` remote, `Branch: net9-port` (the .NET 9 replica, branched from
  `main` at `3fa79c9`; `main` keeps its own ledger), `USE_CUSTOM_CHANGES` defined in
  `Directory.Build.props` (every `.csproj`) and `Loader/Loader.vcxproj`, the four-build commands,
  and this branch's rejoin history. A header inherited from `main` is corrected by the first run
  that writes the ledger.
- **Rows 1-61** were landed on `main` before the branch point; their commits are ancestors here, and
  the port carried their content into the .NET 9 files. Their Notes describe `main`'s tree (line
  numbers, MSBuild results, guard counts) and are history, not this branch's figures.
- **Rows 62 onwards** are seeded by the normal walk, even when this run's fetch brought nothing new,
  with Notes carrying only the reference: `main: <landing sha> (<status>, <handling>)`. When a row
  lands, its Notes keep that reference and add what happened here.
- **Handling.** Port-mechanical transforms keep Handling `as-is` and are listed in Notes as
  `port: <what>`: the header on a new file, a csproj / `packages.config` / `App.config` hunk with no
  SDK counterpart, an API-map swap, a `BloogBot/UI/` change carried into `BloogBot.UI.Core` and both
  shells. `needed` and `requested` keep their meaning for anything the customizations, a net9-only
  fix or the user forced.
- **"Fork changes since the rejoin"** lists this branch's own fixes - the `BloogBot_net9:` commits
  after `3fa79c9` - not `main`'s `migrate-to-net9` merge `0df33fa`, which is not in this history.
  **"Unguarded customizations"** also lists the port itself, which is unguarded by design.
  **"Notes carried forward"** never takes `main`'s build or rejoin notes.
- **`PORT_STATUS.md`** is updated in the same commit whenever a landing adds an API-map swap or a
  deviation, or removes a `POTENTIAL BUG FOUND` tag.
- **`upstream_info.txt`** names the upstream commit **this branch** is synced through, written from
  this branch's ledger only; it may trail `main`'s.

### Commits behind, and rejoining, on this branch

GitHub counts every branch of the fork against `DrewKestell/BloogBot:main`, separately.
`net9-port`'s count is `git -C "$FORK" rev-list --count HEAD..upstream/main` - every upstream commit
after this branch's last rejoin, landed here or not. `main`'s rejoins do nothing for it. The aim is
the same as on `main`: once this branch has landed everything, rejoin it so GitHub shows it **0
behind**, and from then on, until upstream moves, report it as caught up and 0 behind - never as
behind.

- **Caught up** means *this* ledger's high-water mark equals a freshly fetched `upstream/main`.
  `main` being caught up says nothing about this branch.
- **The insertions-only check does not apply.** `git diff upstream/main HEAD` has deletions by design
  (header lines, SDK csproj, API-map swaps, the hostfxr loader, the port's `.gitignore`); do not
  chase them, and do not read "do not paper over it with a merge" as forbidding the rejoin here.
  Prove two things instead, and record both in the rejoin note:
  1. **Coverage** - every upstream commit since this branch's last rejoin has a decided row with a
     landing here (or a skip). `git -C "$FORK" range-diff -s <U>..upstream/main <M>..HEAD -- . ':!UPSTREAM_SYNC.md' ':!upstream_info.txt' ':!.claude' ':!PORT_STATUS.md'`,
     with `U` / `M` the upstream sha and merge commit of the last rejoin (today `a9be5e8` /
     `b5334a2`), must print no `<  -:` line. `>` lines are this branch's own commits. A heavily
     adapted landing that does not pair is matched to its row by hand (or retried with
     `--creation-factor=95`).
  2. **No content change** - the "Clearing it" tree-hash proof.
- **The merge** is `git merge --no-commit --no-ff upstream/main` with `net9-port` checked out, and
  only that. Besides guard conflicts, expect conflicts where this branch carries upstream's change
  in its own form: an SDK csproj against upstream's `<Compile Include>` / `<Reference>` hunks;
  add/add on a file upstream created (ours has the header); the header line against an upstream
  change to a file's first lines; an API-map swap upstream also edited; `BloogBot.sln`
  (modify/delete - `git rm`). Resolve one with `--ours` only when its landing row's Notes record that
  transform; a conflict no row explains still means stop and investigate. Before `write-tree`,
  `git -C "$FORK" diff --cached --stat HEAD` must print nothing - a file it lists is an upstream hunk
  this branch never landed: abort the merge unless its row recorded the drop. `git write-tree` must
  equal the `HEAD^{tree}` noted first; that equality is the proof.
- Commit it as `Merge upstream/main (<sha>) to restore ancestry - tree unchanged`, record it in this
  branch's ledger (header and Notes carried forward, with the before/after
  `rev-list --left-right --count upstream/main...HEAD`), and tell the user to run
  `git push origin net9-port` - a fast-forward. Never push `net9-port` to `origin/main` or
  `origin/migrate-to-net9`. GitHub's count only updates after that push.
- The net9 port skill's "Branch and repositories" section (a separate `BloogBot_net9` repository, a
  root commit, "122 commits behind ... ignore it") is stale: `net9-port` lives in this repository and
  shares its history. This section wins.

### Output on this branch

- Item 1 also names the row's `main` reference (`main: <sha>`, its status and handling), both
  high-water marks (this branch's, and `main`'s from `git show origin/main:upstream_info.txt`) and this
  branch's `rev-list --left-right --count upstream/main...HEAD`. The fetch line reads "upstream has N
  commits this branch's ledger has not seen (M of them already landed on main)".
- Item 2 also says whether `Directory.Build.props` / `.targets`, `UnportedOriginals.targets` or an
  SDK csproj was touched, each `port:` transform applied, UI shell parity, and whether the
  resolution matches `main`'s.
- Item 4 lists the four managed builds (exit code, errors, warnings each), the define proof when it
  ran, and each native build - or says that no native build was needed.
- The `Next:` line names `main`'s reference and any net9-specific conflict prediction, e.g.
  `Next: upstream 39e39ec "CombatStateBase: factor out spell casting into SpellCastingStateBase" (main: 2d7dc04, clean there; here expect a BloogBot.csproj conflict - SDK project - and give SpellCastingStateBase.cs the port header)`.
  Once caught up: `Next: rejoin - merge upstream/main into net9-port (N behind), then git push origin net9-port`.

## Source and target

Target - the fork this skill writes to, remote `origin` = `https://github.com/ornfelt/BloogBot`:

`$code_root_dir/dev/cs/BloogBot_net9` (PowerShell: `$env:code_root_dir\dev\cs\BloogBot_net9`)

`code_root_dir` is an environment variable. Note the `C#` path segment: in PowerShell the `#` must
be inside a quoted string or the rest of the line becomes a comment.

Upstream - `https://github.com/DrewKestell/BloogBot`, branch `main`, wired into the fork itself as
the remote **`upstream`**. There is no separate upstream clone: every upstream read is
`git -C "$FORK" <log|show|diff> ... upstream/main` (or an upstream sha, whose objects the fetch put
in the fork). `upstream/main` is a remote-tracking ref - fetching moves it, nothing else does, and
no run ever checks it out, merges it into `main` (except "Clearing it" below) or writes to it.

```bash
FORK="$code_root_dir/dev/cs/BloogBot_net9"
UPSTREAM_URL="https://github.com/DrewKestell/BloogBot"
```

**The fork and upstream share history** - both descend from the same GitHub repo, and after the
fetch the fork has upstream's objects in it. That makes `git cherry-pick` available, and
cherry-pick is the transfer mechanism this skill uses. Git does the bulk of the work; the run only
hand-resolves what actually conflicts.

The fork point is `1d0057c` ("Merge branch 'main' of github.com:DrewKestell/BloogBot into main",
dkestell, 2023-08-19). It is both the original merge base of `main` and `upstream/main` and the
parent of the first ornfelt commit, so the two ways of deriving it agree. Everything at or before it
is already in the fork by definition and never comes up again. (Since the histories were rejoined -
see "Clearing it" - `git merge-base main upstream/main` returns the last rejoin point instead; the
ledger's ranges still start at `1d0057c`, so every row keeps its place.)

### Fetching

**At the start of every run - every mode, `status` included - make sure the remote exists and fetch
it.** That is what makes recent upstream commits visible; the ledger and `upstream_info.txt` are
then compared against a current `upstream/main`.

```bash
FORK="$code_root_dir/dev/cs/BloogBot_net9"
UPSTREAM_URL="https://github.com/DrewKestell/BloogBot"

# add the remote when it is missing
git -C "$FORK" remote get-url upstream >/dev/null 2>&1 \
  || git -C "$FORK" remote add upstream "$UPSTREAM_URL"
git -C "$FORK" remote get-url upstream        # must print $UPSTREAM_URL

# what is incoming, then the fetch itself
git -C "$FORK" fetch --dry-run upstream 2>&1 | head -20
git -C "$FORK" fetch upstream
git -C "$FORK" log -1 --format='%h %cs %s' upstream/main
```

- **The remote is named `upstream`.** If it already exists with a **different URL**, stop and ask -
  do not repoint it; the user may have wired it to a mirror on purpose. The `.git` suffix and an
  `http`/`https` or trailing-slash difference on the same `github.com/DrewKestell/BloogBot` path
  count as the same URL.
- **Fetch, never pull.** `git fetch upstream` only moves the remote-tracking ref `upstream/main` and
  writes objects; it touches neither `main` nor the worktree, so it is always fine and needs no
  confirmation. `git pull upstream main`, `git merge upstream/main` (outside "Clearing it") or
  `git rebase upstream/main` would pull every unprocessed commit in at once and defeat
  one-commit-at-a-time - never do them.
- **An older `upstream-local` remote** (a path remote into a former `~/Downloads/BloogBot` clone)
  is obsolete. If it is still configured, leave it alone and never fetch from it - its path may be
  gone - and mention once in the summary that `git remote remove upstream-local` tidies it up. The
  ledger's header names the `upstream` remote; a ledger that still mentions `upstream-local` or the
  Downloads clone gets that line corrected by the next run that writes it.
- **When the fetch fails** (offline, GitHub down), say so in one line and carry on with the
  `upstream/main` the fork already has - the ledger still has whatever was pending. If the fork has
  no `upstream/main` at all yet, a run cannot see upstream: stop and report rather than guessing.
- Report what the fetch found in the summary: "upstream has N new commits on `main` since the last
  check, newest `<sha> <subject>`", or "upstream has nothing new". `N` is
  `git -C "$FORK" rev-list --count <ledger's 'Upstream HEAD when last checked'>..upstream/main`.

## Scope guard

- Write only inside `$code_root_dir/dev/cs/BloogBot_net9`.
- **Upstream is read-only.** The `upstream` remote is only ever fetched from (see "Fetching"):
  never push to it, never check out `upstream/main` or an upstream sha, never pull or rebase onto
  it. Reading it is `git log`, `git show`, `git diff`, `git cat-file`, `git ls-tree`, `git rev-list`
  against `upstream/main` or an upstream sha; that is the whole allowed set besides `cherry-pick`
  onto `main`.
- Adding the `upstream` remote when it is missing and `git fetch upstream` are required plumbing
  and always fine. Do not touch `origin`'s configuration, and do not `git fetch origin` or
  `git pull` anything unless the user asks.
- Work on the branch this copy of the skill belongs to: the fork's **`main`** branch, or **`net9-port`**
  (see "Running on the net9-port branch"). The fork's `commented` branch is **out of scope** - never
  check it out, never merge it, never cherry-pick onto it. See "The commented branch" below.
- Do not push. Cherry-pick creates commits in the fork's local branch (`main` or `net9-port`); that is
  as far as a run goes.
- Do not run the bot: it needs a WoW 1.12 / 3.3.5a client, a private server and an injected loader.
  Building is the whole verification story here.

## The commented branch

The fork has a `commented` branch that adds ChatGPT-generated doxygen `///` comments across 286
files, plus the reformatting that came with them, per-project `.cd` class diagrams, five `Doxyfile`s
and `run_doxygen.ps1`. Diffed against `main` with whitespace ignored it contains **no code
differences at all** - only `///` lines, BOM removal and brace reflow. It is functionally identical
to `main`, and the user does not want the comments.

This skill therefore targets `main` and leaves `commented` alone entirely. Do not delete it, do not
rebase it, do not port anything onto it, and never treat it as a source of changes to carry over -
there are none.

If a run starts with `commented` checked out - which is how the tree was found when this skill was
written - switch to `main` during setup and say so in the summary:

```bash
git -C "$FORK" status --short          # must be clean first
git -C "$FORK" checkout main
```

If the worktree is dirty, stop and report rather than stashing the user's work.

## XML doc comments

The bulk doxygen comments live only on the `commented` branch, which is out of scope, so there is no
mass cleanup to do. `main` itself carries just **21** fork-added `///` lines, hand-written in ordinary
commits, in three files:

- `BloogBot/Game/Objects/LocalPlayer.cs` (15)
- `BloogBot/AI/SharedStates/GrindState.cs` (3)
- `BloogBot/AI/SharedStates/ArenaSkirmishQueueState.cs` (3)

Setup removes those. Re-derive the current set rather than trusting the count:

```bash
git -C "$FORK" diff 1d0057c HEAD -- '*.cs' ':!Fasm.NET/' | grep -c '^+[[:space:]]*///'
git -C "$FORK" diff 1d0057c HEAD -- '*.cs' ':!Fasm.NET/' | awk '/^diff --git/{f=$3} /^\+[[:space:]]*\/\/\//{print f}' | sort -u
```

Rules:

- Remove only `///` lines the **fork** added. A `///` block that already existed at the fork point
  stays exactly as upstream wrote it - check with
  `git -C "$FORK" show 1d0057c:<path>` before deleting anything.
- Remove the whole doc block, not just the `<summary>` tags: an orphaned `/// <returns>` produces
  `CS1587 XML comment is not placed on a valid language element`.
- `//` comments the fork added are **kept**. Only `///` goes.
- On every later run: a cherry-pick must never reintroduce fork-authored `///`. Upstream's own
  `///`, if upstream ever adds any, is upstream's code and is taken as-is.
- Never add new `///` when writing guards or resolving conflicts.

## The local customizations

The fork's diff against the fork point is 67 files, +1971/-293. Not all of it is guardable, and the
distinction is the single most important judgement in setup.

### Guard these - C# behavior

| Project | Files | What the fork changed |
| --- | --- | --- |
| `BloogBot` | `AI/Bot.cs` (+367/-70) | Main bot loop rework |
| `BloogBot` | `AI/DependencyContainer.cs` (+137/-31) | New state factories and settings |
| `BloogBot` | `AI/SharedStates/GrindState.cs` (+368/-6) | Wander nodes, waypoint blacklists, forced wp paths, zone/level gating |
| `BloogBot` | `AI/SharedStates/BattlegroundQueueState.cs` (new, +194) | Fork-only state |
| `BloogBot` | `AI/SharedStates/ArenaSkirmishQueueState.cs` (new, +95) | Fork-only state |
| `BloogBot` | `AI/SharedStates/CombatStateBase.cs` (+58/-1) | Threat and npcbot-friend handling |
| `BloogBot` | `AI/SharedStates/MoveToCorpseState.cs` (+113/-24) | Corpse retrieval rework |
| `BloogBot` | `AI/SharedStates/` LootState, MoveToPositionState, MoveToHotspotWaypointState, ReleaseCorpseState, RetrieveCorpseState, StuckState, EquipArmorState | Small behavior deltas |
| `BloogBot` | `AI/StuckHelper.cs`, `MemoryManager.cs`, `Navigation.cs`, `Game/ObjectManager.cs` | Small behavior deltas |
| `BloogBot` | `Game/Objects/LocalPlayer.cs` (+247) | New player helpers |
| `BloogBot` | `Game/Objects/WoWUnit.cs`, `WoWObject.cs`, `Game/Position.cs` (+59/-2) | New members and helpers |
| `BloogBot` | `WardenDisabler.cs` (+28/-24) | vmangos warden handling |
| `ArcaneMageBot` | `ConjureItemsState.cs` (+1) | |
| `ArmsWarriorBot` | `CombatState.cs` (1/1) | |
| `FrostMageBot` | `BuffSelfState.cs`, `ConjureItemsState.cs`, `RestState.cs` | |
| `ShadowPriestBot` | `CombatState.cs` (3/3) | |

So **five** projects need the csproj toggle: `BloogBot`, `ArcaneMageBot`, `ArmsWarriorBot`,
`FrostMageBot`, `ShadowPriestBot`.

### Guard this - C++, with its own toggle

`Loader/dllmain.cpp` (+20/-14): a `skipDebug` flag wrapping the existing `#if _DEBUG`
attach-a-debugger wait, so the loader does not stall 10 seconds. Guarded with `#ifdef` and a
`Loader.vcxproj` preprocessor definition - see below.

### Do not guard these - infrastructure and generated files

- `TargetFrameworkVersion` v4.6.1 to v4.8 plus `<TargetFrameworkProfile />` in every csproj. This is
  a retarget, not a behavior change, and upstream `608ab7f` ("Build settings") makes the **same**
  change - guarding it would create a permanent phantom conflict.
- `FastCall/FastCall.vcxproj` platform-toolset change.
- `BloogBot/Properties/Resources.Designer.cs` and `Settings.Designer.cs` - regenerated by the
  designer, churn only.

### Cannot be guarded - data and config

These have no preprocessor. List them in the ledger under "Unguarded customizations" so a later run
knows to hand-merge rather than look for an `#if`:

- `Sql/clean.sql`, `Sql/npcs.sql`, `Sql/wander_nodes_*.sql` (fork-only files, upstream never touches
  them - no conflict risk)
- `BloogBot/botSettings.json`, `BloogBot/bootstrapperSettings.json`
- `BloogBot/App.config`, `BloogBotTests/app.config`, `Bootstrapper/App.config` - **upstream does
  touch these**, and adds new per-bot `app.config` files. Expect hand-merges.
- `README.md`, `.gitignore`

Once setup has run, the tables above are no longer the source of truth - the `#if USE_CUSTOM_CHANGES`
blocks in the tree are. Find them with:

```bash
git -C "$FORK" grep -n "USE_CUSTOM_CHANGES"
```

## The USE_CUSTOM_CHANGES directive

Every local customization lives behind `#if USE_CUSTOM_CHANGES`. The symbol is defined per project
file, defaults to **on**, and is flipped from the command line for the verification build.

### C# - old-style csproj, and why placement matters

These are **old-style (non-SDK) .NET Framework 4.8 csproj files**, `ToolsVersion="15.0"`. Unlike an
SDK-style project, `DefineConstants` is *assigned* inside each `Configuration|Platform` group:

```xml
  <PropertyGroup Condition="'$(Configuration)|$(Platform)' == 'Debug|x86'">
    <DefineConstants>DEBUG;TRACE</DefineConstants>
    ...
  </PropertyGroup>
  <PropertyGroup Condition="'$(Configuration)|$(Platform)' == 'Release|x86'">
    <DefineConstants>TRACE</DefineConstants>
    ...
  </PropertyGroup>
```

An append group placed *before* those is silently wiped. The two groups therefore go **after the
last `Configuration|Platform` PropertyGroup and before the first `ItemGroup`**:

```xml
  <PropertyGroup>
    <!-- Local customizations on top of upstream BloogBot. Set to false to build
         the tree as upstream wrote it. Override per build with -p:UseCustomChanges=false -->
    <UseCustomChanges Condition="'$(UseCustomChanges)'==''">true</UseCustomChanges>
  </PropertyGroup>

  <PropertyGroup Condition="'$(UseCustomChanges)'=='true'">
    <DefineConstants>$(DefineConstants);USE_CUSTOM_CHANGES</DefineConstants>
  </PropertyGroup>
```

The `Condition="'$(UseCustomChanges)'==''"` on the default is what lets `-p:UseCustomChanges=false`
win; without it the csproj value overrides the command line.

The five projects listed above need this. When a future customization lands in another project, add
the same two groups to that project's csproj **in the same run** - a guarded block in a project that
does not define the symbol silently compiles as the upstream branch, which is a bug no build catches.

### C++ - Loader.vcxproj

`Loader/Loader.vcxproj` sets `PreprocessorDefinitions` in four `ItemDefinitionGroup`s
(`Debug|Win32`, `Release|Win32`, `Debug|x64`, `Release|x64`). Add the property default once near the
top, then append the symbol to each of the four:

```xml
  <PropertyGroup>
    <UseCustomChanges Condition="'$(UseCustomChanges)'==''">true</UseCustomChanges>
    <CustomChangesDefine Condition="'$(UseCustomChanges)'=='true'">USE_CUSTOM_CHANGES;</CustomChangesDefine>
  </PropertyGroup>
```

```xml
      <PreprocessorDefinitions>$(CustomChangesDefine)WIN32;_DEBUG;LOADER_EXPORTS;_WINDOWS;_USRDLL;_CRT_SECURE_NO_WARNINGS;%(PreprocessorDefinitions)</PreprocessorDefinitions>
```

Only `Win32` configurations are built by the solution (`Debug|x86` maps to `Win32` for the vcxproj),
but do all four so the file stays consistent.

Follow the `preprocessor-directives` skill's shape: C# and C++ get real `#if` / `#else` / `#endif`,
nothing else. Do not invent a `BuildFlags` class here.

## Guarding styles

Pure addition - no `#else` branch:

```csharp
#if USE_CUSTOM_CHANGES
            if (ObjectManager.Player.IsGhost)
            {
                return;
            }
#endif
```

Replacement of upstream code - upstream's original goes in the `#else`, verbatim, never deleted:

```csharp
#if USE_CUSTOM_CHANGES
            var waypoint = GetForcedWpPath(currentZone);
#else
            var waypoint = hotspot.Waypoints.OrderBy(w => player.Position.DistanceTo(w)).First();
#endif
```

Early-return overrides keep upstream's body reachable in the `#else` branch, so the
off-configuration does not warn about unreachable code:

```csharp
        private bool NeedToRepair()
        {
#if USE_CUSTOM_CHANGES
            return false;
#else
            return Inventory.GetEquippedItems().Any(i => i.DurabilityPercentage <= 20);
#endif
        }
```

An entire fork-only file (`BattlegroundQueueState.cs`, `ArenaSkirmishQueueState.cs`) is wrapped once,
from the first `using` to the closing brace - not per member. Its `.csproj` `<Compile Include=...>`
entry stays unconditional; an empty translation unit compiles fine.

Rules:

- The `#else` branch must always be upstream's exact code. It is what future cherry-picks patch, and
  it is the only record of what upstream intended. A customization that just deletes upstream code
  still gets an `#else` holding that code.
- A `using` directive needed only by guarded code gets guarded too, or the off-build warns about an
  unused using.
- Do not guard whitespace, comment or formatting differences. Only real behavioral divergence.
- Keep the guards as tight as the change allows - a statement, not a whole method, unless the whole
  method is what diverged.
- Commented-out upstream lines the fork left behind are replaced by a proper `#else` branch; do not
  carry both.
- A new `private` field or method used only by guarded code gets guarded too, or the off-build warns
  `CS0169 field is never used`.

## Modes

Decide from the argument:

1. **Continue (no argument)** - the default and the everyday mode. Work out the next unprocessed
   upstream commit from the ledger, then land it. This is the form meant to be rerun over and over.
   If `UPSTREAM_SYNC.md` does not exist, this runs Setup instead and then stops - setup is a full
   run on its own.
2. **Setup** - `setup`, or the ledger does not exist. Phase 0 below: switch to `main`, strip the
   fork's XML doc comments, guard the customizations, wire up the csproj/vcxproj toggle, prove both
   builds, create the ledger and `upstream_info.txt`. Does **not** continue into a commit; the guarded tree is worth
   reviewing on its own.
3. **Specific commit** - a bare upstream commit id (`5e949d4`), optionally spelled
   `apply <commit-id>`. Land that commit even if it is out of order.
4. **Status** - `status`. Report where the sync stands: fork point, high-water mark, how many
   commits remain, what the next one is, whether a cherry-pick is in progress, and the open
   questions. **Write nothing**, ledger included - the "Fetching" step (remote add, `git fetch
   upstream`) still runs, since it only updates git's remote config and refs, and the counts are
   taken against the freshly fetched `upstream/main`: the commits with no ledger row yet are
   reported as new, not added.
5. **Skip** - `skip <commit-id> <reason>`. Record the commit as skipped in the ledger without
   landing it, with Handling `requested` and a Special handling entry quoting the reason, and move
   the high-water mark past it if it is the next one. Use this when the user has answered "no" to a
   question a previous run asked.
6. **Replay** - `replay <commit-id>`. Redo a commit whose earlier attempt was wrong or incomplete,
   or fix a bug flagged for upstream in the fork too (see "Upstream bug flags"). Update the existing
   ledger row rather than adding a second one. Do not `git reset` the fork to undo the earlier
   attempt unless the user asks - fix forward. A replay the user asked for sets Handling to
   `requested`, and the Special handling entry says what was redone and quotes their request in
   their own words; a flag it fixes is closed with that decision.
7. **Abort** - `abort`. An interrupted cherry-pick is in the working tree and the user wants out:
   `git cherry-pick --abort`, leave the ledger row as `asked`, report.
8. **Mirror** - `mirror <commit-id>`. The user answered "yes" to a pending mirror question from
   step 6: port that commit's upstream fix into the `#if USE_CUSTOM_CHANGES` branch as well, in a
   commit of its own, rebuild both configurations, and clear the question. Lands no new upstream
   commit.
9. **No-mirror** - `no-mirror <commit-id> <reason>`. The user answered "no": leave the `#if` branch
   as it is, record `mirror declined: <reason>` in that row's `Notes`, clear the question. Writes
   only the ledger.

10. **Rebuild** - `rebuild`. Redo the ledger from the fork and `upstream/main` per "Picking up the
    current state", keeping the notes, Special handling entries, flags, mirror verdicts and open
    questions of rows that are still right, commit it, report what changed, stop. Lands no upstream
    commit.
11. **Fetch** - `fetch`. Do "Fetching", then list every upstream commit that has no ledger row yet
    (`sha`, date, origin, subject, and which guarded files it touches - see step 2 of "Landing a
    commit"), and stop. **Write nothing** besides the remote and the fetched refs, ledger included.

A bare `mirror` or `no-mirror` with no commit id means the newest row whose `Notes` say
`mirror pending`. If more than one row is pending and no id was given, list them and ask which.

**Before anything else**, check these things, then do "Fetching":

```bash
FORK="$code_root_dir/dev/cs/BloogBot_net9"
cat "$FORK/UPSTREAM_SYNC.md" 2>/dev/null || echo "NO LEDGER - setup mode"
cat "$FORK/upstream_info.txt" 2>/dev/null
git -C "$FORK" rev-parse --abbrev-ref HEAD      # must be main (or net9-port - see "Running on the net9-port branch")
git -C "$FORK" status --short
ls "$FORK/.git/CHERRY_PICK_HEAD" 2>/dev/null && echo "CHERRY-PICK IN PROGRESS"
git -C "$FORK" remote -v
```

`upstream_info.txt`'s `commit` line(s) and the ledger's high-water mark must name the same commit(s). If they
disagree, the ledger rows decide (see "upstream_info.txt") and the run corrects the file.

A cherry-pick already in progress means a previous run stopped on a conflict question. Do not start
a new commit. Read the ledger's open question, and if the user's answer is in this invocation,
resolve and continue that pick; otherwise re-state the question and stop.

A ledger row whose `Notes` say `mirror pending` is the other kind of unanswered question. That one
leaves no cherry-pick in progress - the commit landed fine - so the tree looks clean and it is easy
to walk straight past. In Continue mode, settle every pending mirror before starting a new commit:
if the user's answer is in this invocation, act on it; otherwise re-state the question and stop.

## Phase 0 - setup

Runs once, before any upstream commit is touched.

### 1. Get onto main and confirm the fork point

```bash
FORK="$code_root_dir/dev/cs/BloogBot_net9"

git -C "$FORK" status --short                  # must be clean
git -C "$FORK" checkout main

git -C "$FORK" merge-base main 1d0057c         # must print 1d0057c...
git -C "$FORK" rev-parse b91b447b^1            # the other derivation - must agree
git -C "$FORK" diff --stat 1d0057c main
git -C "$FORK" diff 1d0057c main
```

Derive the fork point rather than trusting `1d0057c` blindly - the real merge base is
`git -C "$FORK" merge-base main upstream/main` once the remote is fetched (and as long as the
histories have not been rejoined - see "Clearing it"). The literal above is the value at the time
of writing and a sanity check, not an assumption.

That diff is the complete list of what has to end up behind a guard, minus the do-not-guard
categories above. Read all of it before editing.

### 2. Wire the remote

Per "Fetching": add the `upstream` remote if it is missing, fetch it, and confirm
`upstream/main` resolves. It is only ever fetched from.

### 3. Strip the fork's XML doc comments

Per "XML doc comments" above. Three files, 21 lines, on `main`.

### 4. Guard every customization

Apply the guarding styles above, file by file. Follow `minimal-code-changes`: add the directives and
the `#else` bodies, change nothing else. Do not reformat, do not rename, do not fix unrelated
warnings noticed on the way.

Recovering upstream's original text for an `#else` branch:

```bash
git -C "$FORK" show 1d0057c:BloogBot/AI/SharedStates/GrindState.cs
```

`GrindState.cs` (+368/-6), `Bot.cs` (+367/-70) and `DependencyContainer.cs` (+137/-31) are the large
ones and carry most of the risk. Work through them hunk by hunk against the fork-point original;
do not eyeball them.

### 5. Add the csproj and vcxproj toggles

`BloogBot`, `ArcaneMageBot`, `ArmsWarriorBot`, `FrostMageBot`, `ShadowPriestBot` csprojs, plus
`Loader/Loader.vcxproj` if `dllmain.cpp` ended up guarded.

### 6. Prove both configurations

Both must compile. This is the point of the whole phase.

```powershell
$msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
$repo = "$env:code_root_dir\dev\cs\BloogBot_net9"

& $msbuild "$repo\BloogBot.sln" -p:Configuration=Debug -p:Platform=x86 -v:m -nologo -m
Write-Output "exit=$LASTEXITCODE"

& $msbuild "$repo\BloogBot.sln" -p:Configuration=Debug -p:Platform=x86 -p:UseCustomChanges=false -v:m -nologo -m
Write-Output "exit=$LASTEXITCODE"
```

Then confirm the symbol actually flipped, rather than trusting the exit code:

```powershell
& $msbuild "$repo\BloogBot.sln" -p:Configuration=Debug -p:Platform=x86 -v:n -nologo |
    Select-String "USE_CUSTOM_CHANGES"
& $msbuild "$repo\BloogBot.sln" -p:Configuration=Debug -p:Platform=x86 -p:UseCustomChanges=false -v:n -nologo |
    Select-String "USE_CUSTOM_CHANGES"
```

The first must print `/define:...USE_CUSTOM_CHANGES...` lines for the five projects; the second must
print nothing. A guarded block that compiles in both configurations *because the symbol was never
defined* is the classic silent failure, and the old-style `DefineConstants` assignment described
above makes it easy to hit.

### 7. Seed the ledger and stop

Create `UPSTREAM_SYNC.md` (shape below) with the fork point as the high-water mark and a `pending`
row for every upstream commit after it, filled per "Picking up the current state", and
`upstream_info.txt` naming that high-water mark (see "upstream_info.txt"). Report, and do
not continue into the first commit.

## Build notes

- **Use MSBuild, not `dotnet build`.** These are non-SDK .NET Framework 4.8 projects and the
  solution contains four C++ vcxproj projects (`FastCall`, `Navigation`, `NavigationTests`,
  `Loader`). `dotnet build` does not handle them.
- MSBuild lives at
  `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`
  (VS 18 / 2026 Community - the only full VS on this machine). Resolve it with `vswhere` at
  `C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe` if that path ever moves.
  It is not on `PATH`.
- The only solution platform is **x86**; configurations are `Debug` and `Release`. Always pass
  `-p:Platform=x86` - the default `AnyCPU` does not exist in this solution.
- The vcxproj files ask for `PlatformToolset` `v141`/`v142`/`v143`. VS 18 builds them anyway; the
  whole solution was verified green at the time of writing (exit code 0, C++ projects included).
- NuGet on `main` is `packages.config`-based. The `packages/` directory is restored, not checked in
  (`.gitignore` ignores it on both branches). When it is missing or a package is absent, restore it
  with `MSBuild BloogBot.sln -t:Restore -p:RestorePackagesConfig=true` - there is no `nuget.exe` on
  this machine, and `dotnet restore` does not handle these projects. A restore with nothing to do is
  not an error.
- All projects output to the shared `Bot\` directory, so the on- and off-builds overwrite each
  other's artifacts. That is fine for verification but means the last build wins on disk - finish
  with the default (on) configuration so the user's `Bot\` is the one they expect.
- With `-v:m -m` MSBuild may not print a "Build succeeded" summary line. Judge by `$LASTEXITCODE`
  and by grepping the log for `error CS` / `error MSB` / `error C`.

## The ledger

`$FORK/UPSTREAM_SYNC.md` is the progress file. It exists so a run never has to re-derive the history
and so the user never has to remember which commit came last. Every run reads it first and updates
it last.

Setup creates it with this shape:

```markdown
# Upstream sync ledger

Upstream: <https://github.com/DrewKestell/BloogBot> branch `main`, wired into this repo as the
`upstream` remote and fetched at the start of every run (read as `upstream/main`).
Fork point: `1d0057c` - Merge branch 'main' of github.com:DrewKestell/BloogBot into main
High-water mark: `1d0057c` (every commit up to and including this one is decided)
Upstream HEAD when last checked: `<sha>` `<subject>` (<date of the run>)
Remaining after the high-water mark: `<n>`
Local customizations: guarded by `USE_CUSTOM_CHANGES`, defined in `<list of csproj/vcxproj files>`
Branch: `main`. The `commented` branch is out of scope.

Statuses: `pending` (not looked at yet), `applied` (cherry-picked clean), `adapted` (landed,
conflicts resolved by hand), `partial` (part landed, part dropped - the notes say which), `skipped`
(a merge that changes nothing, or deliberately not landed), `asked` (waiting on an answer from the
user, cherry-pick left in progress or aborted).

A commit that landed but raised a step 6 mirror question keeps its real status - it is `applied` or
`adapted`, not `asked`, because the commit itself is done. The pending question lives in the `Notes`
column as `mirror pending` and under "Open questions", and it still blocks the next commit.

Origin: `upstream` (on upstream's own first-parent line), `fork` (reached upstream's `main` only
through a merge - a contributor's fork or branch), `merge` (a merge commit).

Handling: `as-is` (upstream's change landed as upstream wrote it - unguarded, or in the `#else`
branch beside a customization), `needed` (changed because the fork needed it - a hunk dropped or
reshaped, a customization reworked, a fix mirrored into the `#if` branch on the run's own call),
`requested` (changed, skipped or redone because the user asked). Anything but `as-is` has an entry
under Special handling.

| # | Commit | Date | Origin | Subject | Status | Handling | Conflicts | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |

## Special handling

<one entry per row whose Handling is not `as-is`: `#<n> <commit> <subject>` - what was done and
why; for `requested`, the user's request in their own words>

## Flagged for upstream

<one entry per upstream bug flag: `#<n> <commit> <subject>` - the bug, a repro, a suggested fix,
where a PR belongs (DrewKestell/BloogBot or ornfelt/BloogBot), state `open` or `closed (<the
user's decision>)`>

## Unguarded customizations

<the data/config files from the "Cannot be guarded" list, with a line each on what the fork changed,
so a later run hand-merges instead of hunting for an #if that does not exist>

## Open questions

<one bullet per `asked` commit, per `mirror pending` commit, and per skipped-but-arguable commit,
with the question that was put to the user and what it is waiting on. A `mirror pending` bullet
names the commit, the defect, the file and line in the `#if` branch that shares it, and the two
answers: `mirror <commit-id>` or `no-mirror <commit-id> <reason>`>
```

Rules for the ledger:

- **Every upstream commit after the fork point has a row** - landed, skipped, `asked` or
  `pending`. A run that writes the ledger first adds `pending` rows for the commits the ledger has
  none for (the ones the run's `git fetch upstream` brought in), so the file always shows what is
  landed and what is not. A ledger written before the `pending` rows and the Origin / Handling columns
  existed is brought to this shape by the next run, per "Picking up the current state".
- **Rows are chronological and never move.** New rows are appended in commit-date order, never a
  commit before its parent: `git -C "$FORK" log --reverse --date-order --format='%h %ct %s'
  1d0057c..upstream/main`, minus the commits that already have a row. `#` keeps counting up;
  existing rows are never reordered, renumbered or removed. An old commit that only arrives through
  a later merge is appended when it arrives, so its date can be older than the row above it - that
  is expected. **The ledger's row order is the landing order.**
- **Origin**: `merge` when the commit has more than one parent; else `upstream` when
  `git -C "$FORK" rev-list --first-parent 1d0057c..upstream/main` lists it; else `fork`.
- **Handling** as above; `requested` wins over `needed`. A skipped no-change merge is `as-is`:
  skipping it is the rule, not a change. A `no-mirror` answer changes nothing in the fork, so it
  leaves the Handling as it was.
- The **high-water mark** is the last row before the first row that is still `pending` or `asked`.
  A commit landed out of order by mode 3 gets its row filled but does **not** move the mark; the
  mark moves later, when the gap is closed.
- `Remaining` is the `pending` and `asked` rows, recomputed each run, not carried over.
- The `Conflicts` column lists the files git actually conflicted on. It is the column that matters
  next time - it is how a later run knows which files the customizations keep colliding with.
- The `Notes` column carries the real information: how each conflict was resolved, whether a guard
  was moved or rewritten, whether a customization was dropped as obsolete, whether a new csproj
  needed the toggle, and whether either build broke.
- `Notes` also carries the step 6 verdict for every commit that touched a guarded file, in exactly
  one of four words: `mirror pending` (asked, unanswered - blocks the next commit), `mirrored` (the
  fix went into the `#if` branch too, in its own commit), `mirror declined: <reason>` (the user said
  no), or `mirror n/a: <reason>` (the change was a preference or could not apply, so nothing was
  asked). A guarded file touched with no mirror verdict recorded means step 6 was skipped - go back
  and do it rather than assuming it was fine.
- The ledger is a hint that makes orientation cheap, not the source of truth. If it disagrees with
  the fork's working tree, the tree wins and the rows concerned are rebuilt per "Picking up the
  current state" in the same run.

### upstream_info.txt

`upstream_info.txt` in the fork's root, next to `UPSTREAM_SYNC.md` (tracked), names the upstream
commit the fork is synced through - the high-water mark's full 40-character hash:

```text
BloogBot
  commit <full hash of the high-water mark>
```

It changes whenever the high-water mark moves, and is committed together with the ledger whenever
the ledger is committed (see step 8 of "Landing a commit"). Write it from the ledger, never from
`upstream/main`: a fetch that brings new commits does **not** move it - only landing (or skipping)
them does. So after a fetch, the commits the fork still has to take are exactly

```bash
git -C "$FORK" log --reverse --date-order --format='%h %cs %s' \
  upstream/main $(awk '/^ *commit/{print "^" $2}' "$FORK/upstream_info.txt")
```

which is the quick cross-check against the ledger's `pending` rows (equal when nothing was landed
out of order).

**One `commit` line per tip of the mark.** Normally that is one line. Should the mark ever be a
pair - two lines of history that both have decided commits, neither tip containing the other - each
tip gets its own `commit` line, the newest (by commit date) first, and a `<high-water>..upstream/main`
range means `upstream/main ^<tip> ^<tip>` (the command above already excludes every line). A tip
that is an ancestor of another tip is dropped, which is how a pair goes back to one line. Tools that
read the file (`git_port_status.py` in `my_notes/scripts/git_stats`) exclude every `commit` line
when counting. This rule is the same in every upstream-sync skill.

### Picking up the current state

The ledger can be rebuilt from the fork and `upstream/main` - on setup, in `rebuild` mode, and for
the rows concerned whenever the ledger disagrees with the tree. For every commit in the walk above
(a full rebuild numbers the rows in that order), origin as above, then:

1. **An earlier sync**: the fork's commit that landed it - same subject and author among the fork's
   own commits (`git -C "$FORK" log --format='%h %an %s' HEAD --not upstream/main 1d0057c`; the
   `--not upstream/main` matters once the histories have been rejoined, because the branch then
   contains upstream's original commits too and every subject would match itself), a body naming the sha
   (`--grep='<commit>'` over the same `HEAD` range), or a matching `git patch-id` among the branch's own commits. Its conflicts and resolution give the
   status; a mirror commit (`Mirror <commit> fix ...`) gives `mirrored`.
2. **Already in the code**: with no such commit, check the change against the tree - upstream's
   added lines present (unguarded or in an `#else` branch) and its removed lines gone from the
   off-configuration. All of it in: `applied`, noting `rebuilt, found in the tree (<how found>)`.
   Part of it: `pending` with a note saying which part is there. None: `pending`.
3. **A no-change merge**: `skipped (merge, changes nothing)`.

Keep the notes, Special handling entries, flags, mirror verdicts and open questions of rows the
rebuild confirms; for a row it changes, say in the run's output what it was and what it is now.
Recompute the high-water mark, `Remaining` and `upstream_info.txt` from the rows.

## Landing a commit

### 1. Orient

```bash
FORK="$code_root_dir/dev/cs/BloogBot_net9"

cat "$FORK/UPSTREAM_SYNC.md"                       # the cheap answer first
# then "Fetching": remote add if missing, git fetch upstream

# the commits with no ledger row yet get pending rows, in this order
git -C "$FORK" log --reverse --date-order --format='%h %ct %s' 1d0057c..upstream/main
```

Add the `pending` rows first (see "The ledger"). The next commit is the ledger's first `pending`
row. In mode 3 it is the commit the user named instead - it has to be reachable from
`upstream/main` (`git -C "$FORK" merge-base --is-ancestor <commit> upstream/main`); if it is not,
say so and stop rather than picking a commit from somewhere else.

At the time of writing, **61** commits sit after the fork point, from `a5e450a` ("More information
when building path") to `a9be5e8` ("BeastmasterHunterBot: LOS checks, pet management, rest state
rewrite"). They are mostly small and single-purpose, unlike the AmeisenBotX sync.

Exactly **one** is a merge commit: `f22af34` ("Merge branch 'main' of github.com:DrewKestell/BloogBot
into main"), joining `569d3cb` and `a5e450a`. Test before picking - this prints `1` for a merge and
`0` otherwise:

```bash
git -C "$FORK" rev-list --no-walk --count --merges <commit>
```

#### Merge commits

A merge's parents have rows above it, so they are already landed. Read what the merge itself did:

```bash
git -C "$FORK" show --remerge-diff <commit>
git -C "$FORK" show --cc <commit>
```

- **Empty** - it only joins its parents (`f22af34` is one): record it `skipped (merge, changes
  nothing)`, Handling `as-is`, and stop the run there as for any decided commit. No cherry-pick.
- **Not empty** - a conflict resolved in code, or anything beyond its parents: land that
  resolution like any other commit, through steps 2-8, with the `--remerge-diff` as the change.
  **Never `cherry-pick -m 1`**: that re-applies the second parent's whole line, whose commits have
  rows of their own. Make the same edits by hand, then commit them with the merge's subject and a
  body saying it is the resolution of upstream merge `<commit>`.

### 2. Read the whole commit before touching anything

```bash
git -C "$FORK" show --stat <commit>
git -C "$FORK" show <commit> -- <the guarded files>
```

The second command is the one that predicts the run: it shows whether this commit collides with a
customization at all, and it is also the first look at the step 6 question - read it asking whether
upstream is correcting a defect or changing a preference, because a correction in a file that
carries guards is a mirror candidate even when the pick goes in clean. Cross-check against the files
that carry guards:

```bash
git -C "$FORK" grep -l "USE_CUSTOM_CHANGES"
```

**Every customized file still exists at upstream HEAD** - no guard subject was deleted or renamed
upstream, which is the good case. Upstream touch counts on the heavily customized files, over the
61 commits:

| File | Upstream commits touching it |
| --- | --- |
| `BloogBot/AI/Bot.cs` | 7 |
| `BloogBot/AI/SharedStates/CombatStateBase.cs` | 5 |
| `BloogBot/AI/DependencyContainer.cs` | 4 |
| `FrostMageBot/ConjureItemsState.cs` | 4 |
| `FrostMageBot/RestState.cs` | 3 |
| `BloogBot/Game/Objects/LocalPlayer.cs` | 2 |
| `ShadowPriestBot/CombatState.cs`, `ArmsWarriorBot/CombatState.cs` | 2 each |
| `BloogBot/AI/SharedStates/MoveToCorpseState.cs`, `BloogBot/WardenDisabler.cs` | 1 each |
| `BloogBot/AI/SharedStates/GrindState.cs`, `BloogBot/Game/Position.cs`, `Loader/dllmain.cpp` | 0 |

**Conflicts on `Bot.cs`, `DependencyContainer.cs` and `CombatStateBase.cs` are certain, not
hypothetical.** That is the normal case, not a failure.

Commits worth reading with extra care, because upstream implements something the fork already did
its own way - each of these is a likely **ask**:

| Commit | Subject | Why it collides |
| --- | --- | --- |
| `8b35954` | CombatStateBase: add a setting to permanently blacklist problematic targets | The fork has its own target/waypoint blacklisting |
| `f3f6858`, `4f74bd7`, `1260c1b`, `6d24d14` | various "check for stuckness" | The fork has `StuckHelper` and `StuckState` customizations |
| `e371754` | MoveToCorpseState: res from graveyard if corpse is unreachable | The fork rewrote `MoveToCorpseState` (+113/-24) |
| `5b4f37c` | Add auto login support | New `LoginState`, new csproj entries |
| `5e949d4`, `24f4359`, `0f254be`, `1e39908` | auto gathering / auto skinning | New states wired through `Bot.cs` and `DependencyContainer.cs` |
| `b353f7d` | MoveToTargetState: factor out common logic into a base class | Restructures a file family the fork touches |
| `a5d5325`, `1b9fbef` | RPC service, StreamJsonRpc dependency | New package references in csprojs that carry the toggle |

`608ab7f` ("Build settings") makes the **same** v4.6.1 to v4.8 retarget the fork already made. Expect
it to conflict trivially or come out empty - take upstream's version and note it; do not guard it.

Upstream also adds a per-bot `app.config` to most bot projects. The fork edited three `App.config`
files. Hand-merge, do not guard.

#### Upstream bug flags

When the commit's own change has an evident, reproducible bug - in the lines it adds or changes,
not in the code around them - flag it. This is not the step 6 mirror question, which is about a
fix upstream made; a flag is about a bug upstream introduced.

- The commit is still landed exactly as upstream wrote it, and the run carries on. Never fix it
  on your own.
- Add an entry under "Flagged for upstream": the bug, a repro (the bot state or steps and what
  goes wrong), a suggested fix, and where a pull request belongs: `DrewKestell/BloogBot` for a bug
  in upstream's code, `ornfelt/BloogBot` when it only bites the fork - e.g. the `#if
  USE_CUSTOM_CHANGES` branch calls the new code in a way upstream does not. The note names it.
  Never open the pull request.
- It stays `open` until the user decides. When they want the fork fixed too, `replay <commit>`
  fixes it forward in a commit of its own - behind `USE_CUSTOM_CHANGES`, the fix in the `#if`
  branch and upstream's text kept in the `#else` - with Handling `requested` and a Special
  handling entry quoting their request; the flag is closed with their decision either way.

### 3. Cherry-pick

```bash
git -C "$FORK" cherry-pick <commit>      # never for a merge - see "Merge commits"
```

Three outcomes:

- **Clean** - git committed it. Skip step 4 and go to step 6 - a clean pick still has to answer the
  mirror question if it touched a guarded file. Status `applied`.
- **Conflicts** - git stopped. Go to step 4. Status will be `adapted`.
- **Empty** - "The previous cherry-pick is now empty". The change is already in the fork. Use
  `git cherry-pick --skip`, status `applied`, note says it was already present.

### 4. Resolve conflicts

```bash
git -C "$FORK" status --short | grep "^UU\|^AA\|^DU\|^UD"
git -C "$FORK" diff --diff-filter=U
```

**The default rule when a commit conflicts with a customization:** if upstream's change would
benefit the `#if USE_CUSTOM_CHANGES` branch as much as the `#else` one, put it in **both** - take
upstream's text into `#else`, and re-express the same change on top of the customization in `#if`.
A fix that is right for upstream's code is usually right for the fork's code too, and only landing
it in `#else` leaves the bug in the half that actually runs.

**If that is not clear-cut, ask the user to verify rather than guessing** - and never ask bare:
come with a recommended resolution, spelled out as the clean, logical way to resolve it, plus the
reasoning and the alternatives you rejected.

For each conflicted file, work out which of these it is:

- **Conflict away from the guards** - upstream changed code the fork never touched, and git only
  failed because of nearby context. Take upstream's side. Resolve and move on.
- **Upstream edits the `#else` branch** - upstream improved the code the fork replaced. Take
  upstream's new text into the `#else` branch and leave the `#if` branch alone for now. The
  customization still wins when the symbol is on, and the off-build now tracks upstream. This is the
  common, clean case - but it is also exactly where a bug fix can end up applying only to the
  configuration nobody runs, so step 6 asks whether it belongs in the `#if` branch too.
- **Upstream edits the `#if` branch's subject** - upstream changed the same behavior the fork
  customized. Update **both** branches: upstream's text in `#else`, and the customization
  re-expressed on top of upstream's new shape in `#if`. Say in the notes what the customization now
  looks like.
- **Upstream adds a new state or file the fork has its own version of** - take upstream's file
  unguarded, and reconcile the wiring in `Bot.cs` / `DependencyContainer.cs` inside the guards. Ask
  if the two would fight at runtime.
- **Upstream deletes or renames the code the guard wraps** - the customization has nowhere to live.
  This is an **ask**, always.
- **Upstream makes the customization obsolete** - upstream fixed the same bug, possibly better.
  This is an **ask**, always.

Resolve the first three yourself when the resolution is unambiguous. The conflict markers never
survive - a file with `<<<<<<<` left in it is a failed run.

**Ask the user, and write nothing further, when:**

- a guard's subject was deleted, renamed or restructured beyond recognition upstream;
- upstream implemented the same thing the customization does, so keeping both is redundant or would
  double-fire at runtime (the blacklist, stuckness and corpse-retrieval commits above are the
  expected cases);
- the resolution is a judgement call about behavior rather than a mechanical merge - which of two
  competing target-selection policies should win, for instance;
- resolving would mean rewriting the customization rather than moving it.

Put the question in the summary with: what upstream did, what the customization does, the two or
three concrete options, and a recommendation with its reasoning. Record the commit as `asked`, put
the question under "Open questions" in the ledger, and stop. Leave the cherry-pick in progress so
the next run can finish it - say so explicitly in the summary, and say that `abort` backs it out.

Do not guess at a behavioral resolution to keep a run moving. An `asked` run is a complete, correct
run.

### 5. Finish the pick

```bash
git -C "$FORK" add <resolved files>
git -C "$FORK" cherry-pick --continue --no-edit
```

Then append the fork's own trailer to the message, so the history says what was adapted:

```bash
git -C "$FORK" commit --amend --no-edit
```

Keep upstream's subject line verbatim - that is what makes the ledger and `git log` line up. Add a
body paragraph only when conflicts were resolved, saying which files and how. **Never use double
quotes (`"`) in the message** - where a quote is needed, use a single quote (`'`). **Never add a
`Co-Authored-By` trailer** - these commits carry upstream's authorship, not Claude's.

```text
CombatStateBase: add a setting to permanently blacklist problematic targets

Cherry-picked from upstream 8b35954. Resolved CombatStateBase.cs: upstream's new
blacklist setting went into the #else branch, the fork's own blacklist was
re-expressed on top of it in the #if branch.
```

### 6. Does the fix also belong in the `#if` branch?

A guard splits the code in two, and a cherry-pick only ever patches upstream's half. So an upstream
**bug fix** that lands in an `#else` branch fixes the configuration nobody runs and leaves the
customization - the code that actually executes - carrying the bug. That is the single most likely
way this sync quietly goes wrong, and no build catches it: both configurations still compile.

Run this check on **every** commit that touched a guarded file, whether or not it conflicted. A
clean cherry-pick is not evidence that the change was irrelevant to the `#if` branch; it usually
just means git found enough context to place the hunk without asking.

```bash
# which guarded files did this commit touch?
comm -12 <(git -C "$FORK" show --name-only --format= <commit> | sort -u) \
         <(git -C "$FORK" grep -l "USE_CUSTOM_CHANGES" | sort -u)
```

For each one, read what upstream changed and then read the `#if` branch beside it, and decide which
of these it is:

- **A fix whose subject exists in the `#if` branch too** - upstream corrected something the fork
  copied, inherited, or rewrote around, and the same defect is sitting in the customization. This is
  an **ask**. Typical shapes: a null or bounds check added before a dereference, an inverted or
  off-by-one condition, a wrong constant, offset or action-slot id, a handle or frame that was never
  released, an exception that was swallowed and should not be, a call that has to move above or
  below another to be correct.
- **A fix that cannot apply** - the `#if` branch already handles that case its own way, or the code
  upstream fixed is code the fork deleted outright, or the fix is in a path the customization never
  reaches. Say so in the notes and move on. No ask.
- **Not a fix at all** - a tuning value, a feature, a preference, a refactor, a log line. The fork
  chose its own value or shape on purpose. Leave the `#if` branch alone; that is what the guard is
  for. No ask.

The hard part is telling the first from the third, and the tie-break is intent: ask whether upstream
was **correcting** something or **changing** something. `Task.Delay(25)` becoming `Task.Delay(40)`
is a change - the fork's `100` stands. A missing `!= null` before `.Name` is a correction, and the
fork's rewritten block dereferences the same thing, so it needs the same check.

**When it is a fix that applies and mirroring it is unambiguous, mirror it in the same run.** That
is the same rule as step 4: if the fix benefits the `#if USE_CUSTOM_CHANGES` branch as much as the
`#else` one, it belongs in both. Unambiguous means the same defect is plainly there in the `#if`
branch, the mirrored change is mechanical, and nothing about the fork's chosen behavior changes.
Land the commit first (steps 5 and 7), then mirror it in a commit of its own as described below, and
record `mirrored` in that row's `Notes` - no question needed.

**When it is not clear-cut, ask the user to verify instead of guessing.** Not clear-cut means the
mirrored fix would touch behavior the fork chose on purpose, the customization would have to be
reshaped to carry it, or it is genuinely uncertain whether the defect is present in the `#if` branch
at all. Do not hold the commit back waiting for the answer - the commit is upstream's and is correct
on its own terms. Finish steps 5 and 7 as usual, record the commit with its real status, and add the
mirror question on top:

- put it under "Open questions" in the ledger, keyed to the commit;
- append `mirror pending` to that row's `Notes`;
- state it in the summary with: the defect upstream fixed, the exact place in the `#if` branch that
  has the same defect (file and line), what the mirrored fix would look like, and a recommended
  resolution - the clean, logical fix, with its reasoning and the alternatives you rejected.

Then stop. The next run answers it with `mirror <commit-id>` or `no-mirror <commit-id> <reason>`.

A run mirrors in the same pass when the fix is clear-cut as above, or when the user has already said
yes in that invocation - for instance `apply <commit-id>` together with an explicit instruction to
mirror, or a `mirror` argument naming the commit just landed. When mirroring:

- edit the `#if` branch only; the `#else` branch keeps upstream's text exactly as cherry-picked;
- keep the mirrored fix as close to upstream's wording as the customization's shape allows, so the
  two branches stay comparable next time;
- rebuild both configurations (step 7) - a mirror is a real code change and can break either side;
- commit it **separately** from the cherry-pick, so a bad mirror can be reverted without losing the
  upstream commit. Subject shape: `Mirror <commit> fix into the USE_CUSTOM_CHANGES branch`;
- clear the open question if one was raised, and record `mirrored` in the row's `Notes` (replacing
  `mirror pending` when it is there);
- set the row's Handling - `needed` for a clear-cut mirror made on the run's own call, `requested`
  for one the user said yes to - and add its Special handling entry.

If the answer was no, change `mirror pending` to `mirror declined: <reason>` and clear the question.
Do not raise the same question again on a later run.

### 7. Build both configurations

```powershell
$msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
$repo = "$env:code_root_dir\dev\cs\BloogBot_net9"

& $msbuild "$repo\BloogBot.sln" -p:Configuration=Debug -p:Platform=x86 -p:UseCustomChanges=false -v:m -nologo -m
Write-Output "off exit=$LASTEXITCODE"

& $msbuild "$repo\BloogBot.sln" -p:Configuration=Debug -p:Platform=x86 -v:m -nologo -m
Write-Output "on exit=$LASTEXITCODE"
```

Both must reach exit code 0. **The off-build is not optional** - it is the only thing that proves the
`#else` branches still compile against upstream's new code, and it is exactly what a cherry-pick is
most likely to have broken. Run it first and the on-build second, so `Bot\` ends up holding the
default configuration.

Fix compile errors caused by this commit. Do not fix pre-existing breakage the commit did not cause -
report it instead. If the tree was already broken before the run, say so, so it is not mistaken for
a result of the port.

If the off-build fails while the on-build passes, the fault is almost always an `#else` branch that
was not updated with upstream's change. Go back to step 4 rather than deleting the guard.

A warning count that jumps is worth a look, but only errors block a run. `CS1587` / `CS1570`
XML-comment warnings are the specific ones to watch: on `main` after setup there should be none, and
any that appear mean fork-authored `///` crept back in.

### 8. Record

Update `UPSTREAM_SYNC.md`: fill the commit's row (status, Handling, `Conflicts`, notes), add its
Special handling entry when the Handling is not `as-is` and its upstream flag if it raised one,
move the high-water mark if this commit closed the gap (updating `upstream_info.txt` with it),
refresh `Upstream HEAD when last checked`
and `Remaining`, and add or clear any open question. Commit the ledger update as part of the cherry-pick commit
(`git commit --amend`) or as a separate follow-up commit - either is fine, but do not leave it
uncommitted. `upstream_info.txt` is staged with the ledger either way:

```bash
git -C "$FORK" add UPSTREAM_SYNC.md upstream_info.txt
```

## One commit at a time

A run lands exactly one upstream commit. Batching two of them makes the diff unreviewable and makes a
bad conflict resolution impossible to bisect later. The single exception is a commit that plainly
cannot compile without its immediate follow-up - `1b9fbef` ("build config: add dependency
StreamJsonRpc") and `a5d5325` ("bot: add an RPC service") are the obvious pair, as are the four
gathering commits. Say so, name the follow-up, and either take it in the same run or stop and ask,
whichever keeps the run reviewable.

Setup is its own run and lands no commits. So is a `mirror` run: porting a fix into the `#if` branch
is its own commit and its own run, and it never picks up the next upstream commit afterwards.

## Verification

- MSBuild Debug|x86 with `UseCustomChanges` at its default (on).
- The same build with `-p:UseCustomChanges=false`.
- `git -C "$FORK" rev-parse --abbrev-ref HEAD` - must still name the branch the run started on (`main`,
  or `net9-port`).
- `git -C "$FORK" status --short` at the end - it should be clean, or show only files the run
  deliberately left uncommitted. A stray `.orig` or `.rej` file means a resolution was left
  half-done.
- `git -C "$FORK" log --oneline -3` so the summary shows the commit that was created.
- `git -C "$FORK" grep -c "USE_CUSTOM_CHANGES" -- ':!*.md'` - the guard count (code only) should only ever change for a
  reason the run can name.
- `git -C "$FORK" diff 1d0057c HEAD -- '*.cs' ':!Fasm.NET/' | grep -c '^+[[:space:]]*///'` - should be 0 after
  setup, and stay 0 unless upstream itself added the doc comments.
- Every guarded file the commit touched has a step 6 mirror verdict in the ledger row's `Notes`.
  Silence there is not a pass; it means the check did not happen.
- If either build was skipped or failed, say so plainly rather than reporting success.

## Output expectations

Every run ends with, in this order:

1. **What the commit was** - upstream sha, origin, subject, the classification (`applied` /
   `adapted` / `partial` / `skipped` / `asked`) and the Handling. For a setup run: "Phase 0 -
   customizations guarded". Say how many `pending` rows the run added, and any that arrived older
   than the rows above them. Give the high-water mark, whether it moved, and what
   `upstream_info.txt` now names.
   Also the **fetch result**: whether the `upstream` remote had to be added, what `git fetch
   upstream` found (N new commits since the last check, newest `<sha> <subject>`, or nothing new),
   or that the fetch failed and the run used the `upstream/main` it already had.
2. **What changed in the fork** - file by file. For a cherry-pick, the interesting part is the
   conflicts: which files conflicted, and how each was resolved. Say explicitly if a csproj or
   vcxproj was touched, if a guard was added, moved or removed, and if nothing was written.
3. **Behavior** - in plain words, what this changes for someone running the bot: new features from
   upstream, and whether any local customization behaves differently now. Be honest about "probably
   nothing visible". If a customization was reshaped, say what it does now.
4. **Build result** - the exact commands run and whether each passed, with the error and warning
   counts for both configurations. Never report a build as passing without having run it.
5. **Mirror verdict**, for every guarded file the commit touched - one line each saying whether
   upstream's change was a fix that also applies to the `#if` branch, and which of `mirror pending`
   / `mirrored` / `mirror declined` / `mirror n/a` was recorded. Do not leave this out because the
   pick was clean; a clean pick is when it matters most.
6. **Open question**, if the run is `asked` or a mirror is pending:
   - for `asked` - the question, the options, and a recommendation. State that the cherry-pick is
     still in progress and that `abort` backs it out.
   - for `mirror pending` - the defect upstream fixed, the file and line in the `#if` branch that
     has the same defect, what the mirrored fix would look like, and a recommendation. State that
     the commit itself has landed and that the answer is `mirror <commit-id>` or
     `no-mirror <commit-id> <reason>`.
   - **Upstream flags** - a new one in full (bug, repro, suggested fix, where the pull request
     belongs), and how many older ones are still open.
   - **Ledger changes** - rows a rebuild or a disagreement with the tree changed, what they were and
     what they are now.
7. **A `Next:` line** so the following run - and the reader - knows the entry point:

   ```text
   Next: upstream 569d3cb "Perf fixes" (touches Bot.cs, expect a conflict)
   ```

   When a mirror is pending, that is the entry point instead:

   ```text
   Next: answer the mirror question on 8b35954 (mirror 8b35954 / no-mirror 8b35954 <reason>),
         then upstream f3f6858 "MoveToTargetState: check for stuckness"
   ```

## Rerunning

The bare form is designed to be run again and again, from a cold context each time. A run re-derives
its position from `UPSTREAM_SYNC.md` and `upstream_info.txt` plus `git log` against a freshly fetched
`upstream/main`, so a fresh session, a new day or a `/clear` in between changes nothing - and new
upstream commits show up on their own, as `pending` rows, the next time the skill runs.

Five stopping conditions:

- **Done with the commit** - landed or skipped, both builds green, ledger updated, report and stop.
  Do not start the next one.
- **Blocked or unclear** - ask, record `asked`, leave the cherry-pick in progress, stop.
- **Mirror pending** - the commit landed and both builds are green, but upstream's fix looks like it
  belongs in the `#if` branch too. Record the commit with its real status plus `mirror pending`, ask,
  and stop. The commit stays; only the mirror waits. A later `mirror <commit-id>` or
  `no-mirror <commit-id> <reason>` settles it.
- **Setup finished** - report the guarded tree and stop; the user reviews it before commits start
  landing on top.
- **Nothing left** - after this run's fetch, the high-water mark is `upstream/main`. Say the fork
  is caught up with upstream as of the fetch (naming `upstream/main`'s sha and date) rather than
  inventing work; rerunning the skill later fetches again and picks up whatever upstream added. An
  empty run that says "nothing left" is a correct run. If the fetch failed, say "caught up with the
  last fetched `upstream/main`" instead - it is not proof that upstream has nothing new.
  Then check `git -C "$FORK" rev-list --left-right --count upstream/main...HEAD`: when the left
  (behind) number is above 0, make the rejoin merge from "Clearing it" in the same run, without
  asking, so GitHub stops showing the fork as behind - never push; the push (`git push origin <the branch>`,
  `main` or `net9-port`) is the user's, or the upstream-mastermind run's that started this one. The run
  that lands the last pending commit is caught up too, so it makes the same merge. Only a failed proof
  stops it (see "Clearing it").

## The 'N commits behind' banner

Expect GitHub to report the fork as **N commits behind** `DrewKestell/BloogBot`, where N is the
number of upstream commits landed so far - eventually all 61 sitting after the fork point. This is
normal and is **not** a sign that anything is missing.

**Caught up means nothing behind** (the user, 2026-12-18): the fork should not show as behind for
commits it has already landed. Every caught-up run therefore ends with the rejoin merge from
"Clearing it", so once it is pushed GitHub and `git_fork_status.py` show 0 behind, and between
caught-up runs the count is only the commits landed since the last rejoin.

Cherry-pick copies a commit's content but creates a new commit: different parent, different
committer, therefore a different SHA. Upstream's commits never become ancestors of the fork, and
GitHub's comparison counts ancestry, not content. The counter climbs by one per commit landed and
never falls on its own, even when the fork's content is a strict superset of upstream's.

Confirm it is cosmetic rather than assuming it:

```bash
git -C "$FORK" rev-list --left-right --count upstream/main...HEAD   # left = behind, right = ahead
git -C "$FORK" diff --stat upstream/main HEAD                       # must be insertions only (main only - see "Running on the net9-port branch")
```

The second command is the real check. If it shows **only the expected files and zero deletions**,
the fork is upstream verbatim plus the guards and the banner is meaningless.

Note that this fork carries far more local divergence than a handful of guards - a rewritten grind
loop, battleground and arena queue states, wander-node navigation, corpse-retrieval changes and the
waypoint blacklists. The insertions-only property therefore holds **only if every customization was
guarded with upstream's original preserved in an `#else`**, which is exactly what Phase 0 is for. If
the diff shows deletions, the fork is *not* a superset: find out which customization dropped
upstream code instead of guarding it, fix that, and do not paper over it with a merge.

### Clearing it

Only when the sync is **caught up** - the high-water mark equals a freshly fetched `upstream/main`. Never
mid-sync, and with 61 commits to work through that means not for a long while: merging early would
make unprocessed upstream commits ancestors and pull all their content in at once, which defeats
one-commit-at-a-time and makes the ledger's high-water mark a lie. Don't ask first (the user,
2026-12-18): it rewrites nothing, and the tree-hash proof below is what makes it safe. If the proof
fails - a conflict that should not be there, or a `write-tree` hash that differs - run
`git -C "$FORK" merge --abort`, ask, and stop.

```bash
git -C "$FORK" rev-parse HEAD^{tree}                    # note this hash
git -C "$FORK" merge --no-commit --no-ff upstream/main
git -C "$FORK" status --short | grep -E '^(UU|AA|DU|UD|AU|UA)'
```

Read every conflict before resolving. Each one should be a `#if USE_CUSTOM_CHANGES` block against
an **empty** upstream side - upstream contributing nothing, so keeping ours discards nothing. A
conflict in a file that carries no guard means a cherry-pick did not land what it should have:
stop and investigate instead of resolving it.

```bash
git -C "$FORK" checkout --ours <the guarded files>
git -C "$FORK" add <the guarded files>
git -C "$FORK" write-tree                               # MUST equal the hash noted above
```

That tree-hash equality is the proof the merge changed no content - not one byte gained or lost.
Do **not** shortcut this with `git merge -s ours`: that strategy *asserts* the fork already
contains upstream instead of *proving* it, and silently discards the other side if the assertion
is ever wrong. On a fork with this much local divergence that assertion is much less safe than it
looks.

Commit the merge with a message saying why the histories were rejoined and that the tree is
unchanged. Then stop - **the no-push rule still applies**. `git push origin <the branch>` (`main` or
`net9-port`) is the user's (or the upstream-mastermind run's); it is a fast-forward and needs no force. Record the merge in
`UPSTREAM_SYNC.md`.

Afterwards the merge base moves from the fork point to upstream HEAD, so the next run's `rev-list`
range works from there unchanged. Keep cherry-picking one commit at a time - do not switch to a
merge-based flow, which would give up the small, bisectable conflicts that make this skill work.
Just re-merge whenever the counter has climbed again and the fork is caught up.

The sibling `ameisenbotx-upstream-sync` skill hit this first and has the same section; that fork
was rejoined at upstream `e23d5844` on 2026-09-20, going from 6-behind/17-ahead to 0-behind/18-ahead
with a byte-identical tree.
