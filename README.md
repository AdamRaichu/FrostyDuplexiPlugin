# **Dupl**ication **Ex**tension **I**njector (DuplExI)

**DuplExI** is a plugin for **Frosty Editor** that allows plugin authors to quickly and easily add custom duplication extensions to the duplication tool.

## Usage

1. **Create** a new class that inherits from `DuplicationTool.DuplicateAssetExtension`.
2. **Add** the `[RegisterDuplicationExtension]` attribute to your class.
3. **Implement** the `AssetType` property to specify the type of asset you want to duplicate.
4. **Implement** the `DuplicateAsset` method to handle the duplication logic.
5. **Build** the project.


## Example

```csharp
using DuplicationPlugin;
using FrostySdk.Managers;
using System;

namespace YourPlugin
{
    [RegisterDuplicationExtension]
    public class MovieTexture2DuplicationExtension : DuplicationTool.DuplicateAssetExtension
    {
        public override string AssetType => "MovieTexture2Asset";

        public override EbxAssetEntry DuplicateAsset(EbxAssetEntry entry, string newName, bool createNew, Type newType)
        {
            EbxAssetEntry refEntry = base.DuplicateAsset(entry, newName, createNew, newType);

            EbxAsset refAsset = App.AssetManager.GetEbx(refEntry);
            dynamic refRoot = refAsset.RootObject;

            ChunkAssetEntry webmChunk = App.AssetManager.GetChunkEntry(refRoot.ChunkGuid);
            ChunkAssetEntry newWebmChunk = DuplicateChunk(webmChunk);
            refRoot.ChunkGuid = newWebmChunk.Id;

            App.AssetManager.ModifyEbx(refEntry.Name, refAsset);

            return refEntry;
        }
    }
}
```