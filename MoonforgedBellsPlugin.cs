using BepInEx;
using BepInEx.Configuration;
using System.Collections;
using System.Collections.Generic;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System.IO;
using UnityEngine;

namespace Moonforged.Bells
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    public sealed class MoonforgedBellsPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "Moonforged.Bells";
        public const string PluginName = "Moonforged Bells";
        public const string PluginVersion = "0.1.12";

        private const string SmallChurchBellPrefabName = "M_Church_Bell_2m";
        private const string SmallChurchBellClipAssetName = "Assets/Moonforged Bells/Models/Ding Dong bell/Churchbell4_Three_Strikes_Extended_Decay.ogg";
        private const string SwingBellPrefabName = "M_Church_Bell_4m";
        private const string SwingBellClipAssetName = "Hells_Bell_4m_Three_Strikes.ogg";
        private const string LargeChurchBellPrefabName = "M_Church_Bell_6m";
        private const string LargeChurchBellClipAssetName = "Assets/Moonforged Bells/Models/Church Bell/model2/Churchbell3_Three_Strikes.ogg";
        private const string GreatBellPrefabName = "M_Great_Bell";
        private const string DoorBellPrefabName = "M_Door_Bell";
        private const string ControllerPrefabName = "M_Controler";
        private const string ControllerClickAssetName = "Assets/Moonforged Bells/Sound/button.ogg";
        private const string ChurchBellSoundPrefabName = "sfx_Hells_Bell";
        private const string GreatBellSoundPrefabName = "sfx_Great_Bell";
        private const int GreatBellImpactFrame = 48;
        private const int DoorBellAudioStartFrame = 1;
        private AssetBundle bundle;
        private ConfigEntry<bool> smallChurchBellEnabledInHammer;
        private ConfigEntry<bool> swingBellEnabledInHammer;
        private ConfigEntry<bool> largeChurchBellEnabledInHammer;
        private ConfigEntry<bool> greatBellEnabledInHammer;
        private ConfigEntry<bool> doorBellEnabledInHammer;
        private string hammerTab;
        private ConfigEntry<bool> playerDetection;
        private ConfigEntry<bool> linkControllers;
        private ConfigEntry<float> linkRange;
        private ConfigEntry<float> detectionRange;
        private ConfigEntry<float> controllerLinkRange;
        private bool registrationStarted;

        private void Awake()
        {
            bundle = LoadEmbeddedBundle();
            if (!bundle)
            {
                Logger.LogError("Could not load the embedded bells bundle.");
                return;
            }

            smallChurchBellEnabledInHammer = Config.Bind("Pieces", SmallChurchBellPrefabName, true,
                "Show the 2 m Church Bell in the hammer menu. Restart Valheim to apply. Existing bells stay registered. Local setting.");
            swingBellEnabledInHammer = Config.Bind("Pieces", SwingBellPrefabName, true,
                "Show the church bell in the hammer menu. Restart Valheim to apply. Existing bells stay registered. Local setting.");
            largeChurchBellEnabledInHammer = Config.Bind("Pieces", LargeChurchBellPrefabName, true,
                "Show the 6 m Church Bell in the hammer menu. Restart Valheim to apply. Existing bells stay registered. Local setting.");
            greatBellEnabledInHammer = Config.Bind("Pieces", GreatBellPrefabName, true,
                "Show the Great Bell in the hammer menu. Restart Valheim to apply. Existing bells stay registered. Local setting.");
            doorBellEnabledInHammer = Config.Bind("Pieces", DoorBellPrefabName, true,
                "Show the Door Bell in the hammer menu. Restart Valheim to apply. Existing bells stay registered. Local setting.");
            hammerTab = Config.Bind("Categories", "CustomHammerTab", PluginName,
                "Hammer tab for Moonforged Bells pieces. Restart Valheim to apply.").Value.Trim();
            if (string.IsNullOrWhiteSpace(hammerTab))
            {
                hammerTab = PluginName;
            }

            PieceManager.Instance.AddPieceCategory(hammerTab);
            playerDetection = Config.Bind("Controller", "PlayerDetection", true,
                "Ring a linked bell group once when a player enters the detection range of a controller.");
            linkControllers = Config.Bind("Controller", "LinkNearbyControllers", false,
                "Let nearby controllers operate one shared group of bells.");
            linkRange = Config.Bind("Controller", "LinkRange", 15f,
                new ConfigDescription("Maximum distance in metres between a bell and a controller.",
                    new AcceptableValueRange<float>(1f, 50f)));
            detectionRange = Config.Bind("Controller", "PlayerDetectionRange", 25f,
                new ConfigDescription("Player detection radius in metres around each controller.",
                    new AcceptableValueRange<float>(1f, 150f)));
            controllerLinkRange = Config.Bind("Controller", "ControllerLinkRange", linkRange.Value,
                new ConfigDescription("Maximum distance in metres between controllers when linking is enabled.",
                    new AcceptableValueRange<float>(1f, 150f)));
            PrefabManager.OnPrefabsRegistered += OnPrefabsRegistered;
        }

        private void OnPrefabsRegistered()
        {
            if (registrationStarted)
            {
                return;
            }

            registrationStarted = true;
            StartCoroutine(RegisterWhenSceneIsReady());
        }

        private IEnumerator RegisterWhenSceneIsReady()
        {
            while (!ZNetScene.instance)
            {
                yield return null;
            }

            // Keep the bundle backing the audio data alive for playback.
            // The recording contains all three strikes and starts with the animation.
            RegisterBell(LargeChurchBellPrefabName, "6 m Church Bell", ChurchBellSoundPrefabName,
                largeChurchBellEnabledInHammer.Value, 1, LargeChurchBellClipAssetName, useRope: true,
                ("Bronze", 15), ("Tin", 10));
            RegisterBell(SwingBellPrefabName, "4 m Church Bell", ChurchBellSoundPrefabName,
                swingBellEnabledInHammer.Value, 1, SwingBellClipAssetName, useRope: true,
                ("Iron", 10), ("Copper", 5));
            RegisterBell(SmallChurchBellPrefabName, "2 m Church Bell", ChurchBellSoundPrefabName,
                smallChurchBellEnabledInHammer.Value, 1, SmallChurchBellClipAssetName, useRope: true,
                ("Silver", 10), ("Iron", 5));
            RegisterBell(DoorBellPrefabName, "Door Bell", ChurchBellSoundPrefabName,
                doorBellEnabledInHammer.Value, DoorBellAudioStartFrame, "M_Door_Bell.ogg", useRope: false,
                ("Tin", 2));
            RegisterBell(GreatBellPrefabName, "Great Bell", GreatBellSoundPrefabName,
                greatBellEnabledInHammer.Value, GreatBellImpactFrame,
                "Assets/Moonforged Bells/Models/Great Bell/sounffx/Great_Bell.ogg", useRope: false,
                ("RoundLog", 10), ("Copper", 20), ("Wood", 10));
            RegisterController();
        }

        private void OnDestroy()
        {
            PrefabManager.OnPrefabsRegistered -= OnPrefabsRegistered;
            ReleaseBundle();
        }

        private void ReleaseBundle()
        {
            if (bundle)
            {
                bundle.Unload(false);
                bundle = null;
            }
        }

        private static AssetBundle LoadEmbeddedBundle()
        {
            const string resourceName = "Moonforged.Bells.bells";
            var assembly = typeof(MoonforgedBellsPlugin).Assembly;
            using var resource = assembly.GetManifestResourceStream(resourceName);
            if (resource == null)
            {
                return null;
            }

            // Asset lookups can happen after loading the bundle. Load from bytes
            // so Unity has no dependency on the lifetime of the resource stream.
            using var bytes = new MemoryStream();
            resource.CopyTo(bytes);
            return AssetBundle.LoadFromMemory(bytes.ToArray());
        }

        private void RegisterBell(string prefabName, string displayName, string soundPrefabName,
            bool enabled, int audioStartFrame, string clipAssetName, bool useRope,
            params (string Item, int Amount)[] requirements)
        {
            var bell = bundle.LoadAsset<GameObject>(prefabName);
            var animation = bell ? bell.GetComponent<Animation>() : null;
            var strikeClip = bundle.LoadAsset<AudioClip>(clipAssetName);
            if (!bell || !animation || !animation.clip || !strikeClip)
            {
                Logger.LogError($"Could not register {prefabName}. Prefab found: {(bool)bell}. Root animation clip found: {animation && animation.clip}. Audio clip {clipAssetName} found: {(bool)strikeClip}.");
                return;
            }

            var audio = FindAudioTemplate(soundPrefabName);
            if (!audio && soundPrefabName != GreatBellSoundPrefabName)
            {
                audio = FindAudioTemplate(GreatBellSoundPrefabName);
            }

            var swing = animation.clip;
            animation.playAutomatically = false;
            animation.enabled = false;

            var strikeSource = AddStrikeSource(bell, audio, strikeClip);

            // The authored prefab uses Default. Valheim expects build pieces on the piece layer.
            int pieceLayer = LayerMask.NameToLayer("piece");
            if (pieceLayer >= 0)
            {
                foreach (var child in bell.GetComponentsInChildren<Transform>(true))
                {
                    child.gameObject.layer = pieceLayer;
                }
            }

            strikeClip.LoadAudioData();

            var view = bell.GetComponent<ZNetView>() ?? bell.AddComponent<ZNetView>();
            view.m_persistent = true;
            view.m_syncInitialScale = true;

            var sync = bell.GetComponent<ZSyncTransform>() ?? bell.AddComponent<ZSyncTransform>();
            sync.m_syncPosition = false;
            sync.m_syncRotation = false;
            sync.m_syncScale = true;
            sync.m_syncBodyVelocity = false;
            sync.m_characterParentSync = false;

            var ironGate = ZNetScene.instance.GetPrefab("iron_grate") ?? PrefabManager.Instance.GetPrefab("iron_grate");
            var metalPiece = ironGate ? ironGate.GetComponent<Piece>() : null;
            var metalWear = ironGate ? ironGate.GetComponent<WearNTear>() : null;

            var piece = bell.GetComponent<Piece>() ?? bell.AddComponent<Piece>();
            piece.m_name = displayName;
            piece.m_description = useRope ? "Pull the rope to ring the bell three times." : "Interact with the bell to strike it.";
            piece.m_groundOnly = false;
            piece.m_icon = bundle.LoadAsset<Sprite>($"Assets/Moonforged Bells Icons/{prefabName}.png");
            piece.m_placeEffect = metalPiece && metalPiece.m_placeEffect?.m_effectPrefabs?.Length > 0
                ? metalPiece.m_placeEffect : BuildSoundEffect("sfx_build_hammer_metal");

            var wear = bell.GetComponent<WearNTear>() ?? bell.AddComponent<WearNTear>();
            wear.m_health = 1000f;
            wear.m_noRoofWear = true;
            wear.m_destroyedEffect = metalWear && metalWear.m_destroyedEffect?.m_effectPrefabs?.Length > 0
                ? metalWear.m_destroyedEffect : BuildSoundEffect("sfx_metal_blocked");

            if (useRope)
            {
                ConfigureChurchBellRope(bell);
            }

            var preview = bell.AddComponent<BellStrikePreview>();
            preview.Configure(swing, strikeSource, audioStartFrame);
            if (useRope)
            {
                var ropeObject = System.Array.Find(bell.GetComponentsInChildren<Transform>(true), child => child.name == "Rope");
                if (ropeObject)
                {
                    int order = prefabName == SmallChurchBellPrefabName ? 2 : prefabName == SwingBellPrefabName ? 4 : 6;
                    bell.AddComponent<ControllerBell>().Configure(ropeObject.gameObject, preview, order);
                }
            }
            // Put the interaction on the collider objects so Valheim can find it on hover.
            foreach (var collider in bell.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.TryGetComponent<BellPreviewInteraction>(out var interaction))
                {
                    interaction = collider.gameObject.AddComponent<BellPreviewInteraction>();
                }

                interaction.Configure(preview, displayName, useRope ? "Pull rope" : "Strike bell");
            }

            AddBuildPiece(bell, prefabName, enabled, requirements);
        }

        private void AddBuildPiece(GameObject prefab, string prefabName, bool enabled,
            (string Item, int Amount)[] defaults)
        {
            var category = Config.Bind("Bell Hammer Tabs", prefabName, "",
                "Hammer tab override. Leave blank to use CustomHammerTab. Restart Valheim to apply.").Value.Trim();
            if (string.IsNullOrEmpty(category))
                category = hammerTab;
            else if (category != hammerTab)
                PieceManager.Instance.AddPieceCategory(category);

            string defaultRecipe = string.Join(", ", System.Array.ConvertAll(defaults, item => $"{item.Item}:{item.Amount}"));
            string recipe = Config.Bind("Bell Recipes", prefabName, defaultRecipe,
                "Comma-separated item prefab IDs and quantities, e.g. Iron:10, Copper:5. Restart Valheim to apply.").Value;
            var requirements = new List<(string Item, int Amount)>();
            var objectDb = ObjectDB.instance;
            var seen = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (string entry in recipe.Split(','))
            {
                var parts = entry.Split(':');
                string item = parts[0].Trim();
                if (parts.Length != 2 || string.IsNullOrEmpty(item) || !int.TryParse(parts[1], out int amount) ||
                    amount < 1 || !seen.Add(item) || (objectDb && !objectDb.GetItemPrefab(item)))
                {
                    Logger.LogWarning($"Invalid recipe for {prefabName}; using its default recipe.");
                    requirements.Clear();
                    requirements.AddRange(defaults);
                    break;
                }

                requirements.Add((item, amount));
            }

            var config = new PieceConfig
            {
                Enabled = enabled,
                PieceTable = PieceTables.Hammer,
                Category = category,
                CraftingStation = CraftingStations.Forge,
                Usage = new[] { PieceUsages.Decor }
            };
            foreach (var (item, amount) in requirements)
            {
                config.AddRequirement(item, amount);
            }

            if (!PieceManager.Instance.AddPiece(new CustomPiece(prefab, false, config)))
            {
                Logger.LogError($"Could not register {prefabName}.");
            }
        }

        private void RegisterController()
        {
            var prefab = bundle.LoadAsset<GameObject>(ControllerPrefabName);
            if (!prefab)
            {
                Logger.LogInfo($"The bells bundle does not yet contain {ControllerPrefabName}. Rope operation is available.");
                return;
            }

            var view = prefab.GetComponent<ZNetView>() ?? prefab.AddComponent<ZNetView>();
            view.m_persistent = true;
            var ironGate = ZNetScene.instance.GetPrefab("iron_grate") ?? PrefabManager.Instance.GetPrefab("iron_grate");
            var metalPiece = ironGate ? ironGate.GetComponent<Piece>() : null;
            var metalWear = ironGate ? ironGate.GetComponent<WearNTear>() : null;
            var piece = prefab.GetComponent<Piece>() ?? prefab.AddComponent<Piece>();
            piece.m_name = "Bell Controller";
            piece.m_description = playerDetection.Value
                ? "Hides the ropes on nearby church bells and enables player detection. Press to toggle a repeating chime."
                : "Hides the ropes on nearby church bells. Press to toggle a repeating chime.";
            piece.m_groundOnly = false;
            var icon = bundle.LoadAsset<Sprite>($"Assets/Moonforged Bells Icons/{ControllerPrefabName}.png");
            if (icon) piece.m_icon = icon;
            piece.m_placeEffect = metalPiece && metalPiece.m_placeEffect?.m_effectPrefabs?.Length > 0
                ? metalPiece.m_placeEffect : BuildSoundEffect("sfx_build_hammer_metal");
            var wear = prefab.GetComponent<WearNTear>() ?? prefab.AddComponent<WearNTear>();
            wear.m_noRoofWear = true;
            wear.m_destroyedEffect = metalWear && metalWear.m_destroyedEffect?.m_effectPrefabs?.Length > 0
                ? metalWear.m_destroyedEffect : BuildSoundEffect("sfx_metal_blocked");

            var button = System.Array.Find(prefab.GetComponentsInChildren<Transform>(true), child => child.name == "Button");
            var renderers = button ? button.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
            var clickClip = bundle.LoadAsset<AudioClip>(ControllerClickAssetName);
            AudioSource clickSource = null;
            if (clickClip)
            {
                clickClip.LoadAudioData();
                clickSource = AddStrikeSource(button ? button.gameObject : prefab, null, clickClip);
                clickSource.maxDistance = 10f;
            }
            else
            {
                Logger.LogWarning($"The bells bundle does not contain {ControllerClickAssetName}. The controller will toggle silently.");
            }

            var controller = prefab.AddComponent<BellController>();
            controller.Configure(renderers, clickSource,
                playerDetection.Value, linkControllers.Value, linkRange.Value, detectionRange.Value, controllerLinkRange.Value);
            int layer = LayerMask.NameToLayer("piece");
            foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
                if (layer >= 0) child.gameObject.layer = layer;

            var colliders = prefab.GetComponentsInChildren<Collider>(true);
            if (colliders.Length == 0)
                Logger.LogWarning($"{ControllerPrefabName} has no interaction collider.");
            foreach (var collider in colliders)
                if (!collider.GetComponent<ControllerInteraction>())
                    collider.gameObject.AddComponent<ControllerInteraction>().Configure(controller);

            bool enabled = Config.Bind("Pieces", ControllerPrefabName, true,
                "Show the controller in the hammer menu. Restart Valheim to apply.").Value;
            AddBuildPiece(prefab, ControllerPrefabName, enabled, new[] { ("Bronze", 2), ("Wood", 1) });
        }

        private AudioSource FindAudioTemplate(string prefabName)
        {
            var prefab = bundle.LoadAsset<GameObject>(prefabName);
            return prefab ? prefab.GetComponent<AudioSource>() : null;
        }

        private static AudioSource AddStrikeSource(GameObject bell, AudioSource template, AudioClip clip)
        {
            var source = bell.AddComponent<AudioSource>();
            source.clip = clip;
            source.outputAudioMixerGroup = template ? template.outputAudioMixerGroup : null;
            source.volume = template ? template.volume : 1f;
            source.pitch = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = template ? template.minDistance : 1f;
            source.maxDistance = template ? template.maxDistance : 40f;
            source.rolloffMode = template ? template.rolloffMode : AudioRolloffMode.Logarithmic;
            if (template && template.rolloffMode == AudioRolloffMode.Custom)
            {
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff,
                    template.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
            }
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            return source;
        }

        private void ConfigureChurchBellRope(GameObject bell)
        {
            var rope = System.Array.Find(bell.GetComponentsInChildren<Transform>(true), child => child.name == "Rope");
            var ropeMesh = rope ? rope.GetComponent<MeshFilter>() : null;
            var skinnedRope = rope ? rope.GetComponent<SkinnedMeshRenderer>() ?? rope.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (skinnedRope && skinnedRope.sharedMesh)
            {
                bell.AddComponent<BellRopeLength>().Configure(skinnedRope, rope, bell.name == SmallChurchBellPrefabName);
            }
            else if (ropeMesh && ropeMesh.sharedMesh)
            {
                bell.AddComponent<BellRopeLength>().Configure(ropeMesh);
            }
            else
            {
                Logger.LogWarning("The church bell Rope child has no mesh for automatic length.");
            }
        }

        private EffectList BuildSoundEffect(string soundName)
        {
            var sound = ZNetScene.instance.GetPrefab(soundName) ?? PrefabManager.Instance.GetPrefab(soundName);
            if (!sound)
            {
                Logger.LogWarning($"Could not find the bell build sound {soundName}.");
            }

            return new EffectList
            {
                m_effectPrefabs = sound
                    ? new[] { new EffectList.EffectData { m_prefab = sound, m_enabled = true } }
                    : System.Array.Empty<EffectList.EffectData>()
            };
        }
    }
}
