# Inventory service

The Inventory service. Its C# is generated from the pseudocode under `pseudocode/` by the generator in `codegen/`; the generated C# is not committed. Run `bash scripts/generate.sh` before building, and read the generated code on the `generated/main` branch. The service is being built: this file is replaced by the full service documentation (setup, configuration, endpoint, architecture, assumptions and limitations) when it is delivered.

## Commands that work at this commit

```
bash scripts/generate.sh
dotnet build Inventory.slnx -c Release
dotnet test Inventory.slnx -c Release
bash codegen/check.sh
```
