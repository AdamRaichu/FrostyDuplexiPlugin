using DuplicationPlugin;
using Frosty.Core;
using Frosty.Core.Attributes;
using FrostySdk.Interfaces;
using FrostySdk.IO;
using FrostySdk.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static DuplicationPlugin.DuplicationTool;

namespace DuplicationPluginInjectorPlugin
{
    public class DuplicationPluginInjector : StartupAction
    {
        public override Action<ILogger> Action => (logger) =>
        {
            logger.Log("Injecting Duplication Plugin Extensions...");

            // Find the existing DuplicateContextMenuItem instance
            var extension = App.PluginManager.DataExplorerContextMenuExtensions
                .OfType<DuplicationTool.DuplicateContextMenuItem>()
                .FirstOrDefault();

            if (extension == null)
            {
                App.Logger.LogError("Failed to find DuplicateContextMenuItem instance.");
                return;
            }

            // Get the private 'extensions' dictionary via Reflection
            FieldInfo extensionsField = typeof(DuplicationTool.DuplicateContextMenuItem)
                .GetField("extensions", BindingFlags.NonPublic | BindingFlags.Instance);
            
            if (extensionsField == null)
            {
                App.Logger.LogError("Failed to find 'extensions' field in DuplicateContextMenuItem.");
                return;
            }

            var extensionsDict = extensionsField.GetValue(extension) as Dictionary<string, DuplicationTool.DuplicateAssetExtension>;
            if (extensionsDict == null)
            {
                App.Logger.LogError("Failed to retrieve extensions dictionary.");
                return;
            }

            // Scan all loaded plugins for the [RegisterDuplicationExtension] attribute
            int count = 0;
            foreach (var plugin in App.PluginManager.Plugins)
            {
                // Skip if assembly is null
                if (plugin.Assembly == null) continue;

                IEnumerable<Type> types;
                try
                {
                    // Use GetTypes and handle ReflectionTypeLoadException to be robust against broken plugins
                    types = plugin.Assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    // Some types failed to load, but we can still scan the ones that did
                    types = ex.Types.Where(t => t != null);
                    App.Logger.LogWarning($"Plugin assembly {plugin.Assembly.GetName().Name} had some type load issues. Scanning successfully loaded types.");
                }
                catch (Exception ex)
                {
                    App.Logger.LogWarning($"Failed to load types from {plugin.Assembly.GetName().Name}: {ex.Message}");
                    continue;
                }

                foreach (var type in types)
                {
                    try
                    {
                        if (type.GetCustomAttribute<RegisterDuplicationExtensionAttribute>() != null)
                        {
                            // Verify the type inherits from DuplicateAssetExtension
                            if (typeof(DuplicationTool.DuplicateAssetExtension).IsAssignableFrom(type) && !type.IsAbstract)
                            {
                                var newExtension = (DuplicationTool.DuplicateAssetExtension)Activator.CreateInstance(type);
                                if (!extensionsDict.ContainsKey(newExtension.AssetType))
                                {
                                    extensionsDict.Add(newExtension.AssetType, newExtension);
                                    App.Logger.Log($"Registered duplication extension: {newExtension.AssetType} ({type.Name})");
                                    count++;
                                }
                                else
                                {
                                    extensionsDict.Remove(newExtension.AssetType);
                                    extensionsDict.Add(newExtension.AssetType, newExtension);
                                    App.Logger.Log($"Overrode existing duplication extension for '{newExtension.AssetType}' ({type.Name})");
                                    count++;
                                }
                            }
                            else
                            {
                                App.Logger.LogWarning($"Type {type.Name} has RegisterDuplicationExtension attribute but does not inherit from DuplicateAssetExtension or is abstract.");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log and skip if we can't check attributes or instantiate (e.g. further type load errors)
                        App.Logger.LogWarning($"Could not process type {type.Name} from {plugin.Assembly.GetName().Name}: {ex.Message}");
                    }
                }
            }

            App.Logger.Log($"Injected {count} duplication extensions.");
        };
    }

    /*
    [RegisterDuplicationExtension]
    public class MovieTexture2DuplicationExtension : DuplicateAssetExtension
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
    } */
    /*
    [RegisterDuplicationExtension]
    public class FakeMeshDuplicationExtension : DuplicateAssetExtension
    {
        public override string AssetType => "MeshAsset";

        public override EbxAssetEntry DuplicateAsset(EbxAssetEntry entry, string newName, bool createNew, Type newType)
        {
            App.Logger.Log("Hah! You don't get mesh duping.");
            return base.DuplicateAsset(entry, newName, createNew, newType);
        }
    }
    */
}
