# playground/

Your workspace for the **Start from zero** labs (S1–S9 in the guide) and any practice that says "build it yourself".

- Do not copy from `src/` during S1–S9. Type the commands and the code yourself.
- `Directory.Build.props` and `Directory.Packages.props` in this folder cut playground projects off from the
  repo's build settings, so everything you create behaves like a brand-new solution on a clean machine.
- Projects here are not part of `EfPractices.slnx`, so they never break the main build or CI.

```bash
cd playground
mkdir TodoApp && cd TodoApp
dotnet new sln -n TodoApp
dotnet new console -n TodoApp.Cli -o src/TodoApp.Cli
dotnet sln add src/TodoApp.Cli
# ...continue with lab S1 in the guide
```
