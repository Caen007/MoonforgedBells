using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Moonforged.Bells
{
    internal sealed class ControllerBell : MonoBehaviour
    {
        internal static readonly HashSet<ControllerBell> Instances = new HashSet<ControllerBell>();
        [SerializeField] private GameObject rope;
        [SerializeField] private BellStrikePreview playback;
        [SerializeField] private int order;
        private ZNetView view;
        private BellController controller;
        private long lastRound;
        private BellController lastConductor;

        internal int Order => order;
        internal float Duration => playback.Duration;
        internal string Id => view.GetZDO().m_uid.ToString();
        internal bool Ready => view && view.IsValid();
        internal bool Linked => controller;

        internal void Configure(GameObject ropeObject, BellStrikePreview preview, int size)
        {
            rope = ropeObject;
            playback = preview;
            order = size;
        }

        private void OnEnable()
        {
            view = GetComponent<ZNetView>();
            Instances.Add(this);
        }

        private void OnDisable() => Instances.Remove(this);

        internal void SetController(BellController next)
        {
            controller = next;
            if (rope.activeSelf == Linked) rope.SetActive(!Linked);
        }

        internal bool Scheduled(BellController conductor, long start, double elapsed)
        {
            if (lastConductor == conductor && lastRound == start)
                return true;

            if (!playback.TryStrikeAfter(elapsed))
                return false;

            lastConductor = conductor;
            lastRound = start;
            return true;
        }
    }

    internal sealed class BellController : MonoBehaviour
    {
        private const float ButtonUseRange = 6f;
        private const double StaggerSeconds = 1.5;
        private const double NetworkLead = 0.35;
        private const string ToggleRpc = "MoonforgedBellController.Toggle";
        private const string ClickRpc = "MoonforgedBellController.Click";
        private const string LoopKey = "mf_bell_loop";
        private const string ToggleTimeKey = "mf_bell_toggle_time";
        private const string RoundKey = "mf_bell_round";
        private const string PendingKey = "mf_bell_pending";
        private static readonly HashSet<BellController> Instances = new HashSet<BellController>();
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Renderer[] buttonRenderers;
        [SerializeField] private AudioSource click;
        [SerializeField] private bool detectPlayers;
        [SerializeField] private bool linkControllers;
        [SerializeField] private float linkRange;
        [SerializeField] private float detectionRange;
        [SerializeField] private float controllerLinkRange;
        private HashSet<long> inside = new HashSet<long>();
        private HashSet<long> observed = new HashSet<long>();
        private MaterialPropertyBlock emissionBlock;
        private ZNetView view;
        private bool lit;
        private bool glowInitialized;
        private static float nextRefresh;

        private bool Ready => view && view.IsValid();
        private string Id => view.GetZDO().m_uid.ToString();

        internal void Configure(Renderer[] renderers, AudioSource clickSource, bool detection, bool link, float range,
            float playerRange, float buttonRange)
        {
            buttonRenderers = renderers;
            click = clickSource;
            detectPlayers = detection;
            linkControllers = link;
            linkRange = range;
            detectionRange = playerRange;
            controllerLinkRange = buttonRange;
        }

        private void Awake()
        {
            view = GetComponent<ZNetView>();
        }

        private void Start()
        {
            if (!Ready) return;
            view.Register<ZDOID>(ToggleRpc, OnToggle);
            view.Register<ZDOID>(ClickRpc, OnClick);
        }

        private void OnEnable() => Instances.Add(this);

        private void OnDisable()
        {
            Instances.Remove(this);
            if (!Instances.Any(controller => controller.Ready))
                foreach (var bell in ControllerBell.Instances)
                    if (bell.Ready) bell.SetController(null);
        }

        private void Update()
        {
            if (!Ready || !ZNet.instance || Time.unscaledTime < nextRefresh)
                return;

            nextRefresh = Time.unscaledTime + 0.10f;
            Refresh();
        }

        private static void Refresh()
        {
            var controllers = Instances.Where(controller => controller.Ready)
                .OrderBy(controller => controller.Id, StringComparer.Ordinal).ToArray();
            var owners = new Dictionary<BellController, BellController>();
            var groups = new Dictionary<BellController, List<ControllerBell>>();
            var buttons = new Dictionary<BellController, List<BellController>>();
            foreach (var controller in controllers)
            {
                if (owners.ContainsKey(controller))
                    continue;

                groups.Add(controller, new List<ControllerBell>());
                buttons.Add(controller, controller.GetGroup(controllers));
                foreach (var button in buttons[controller])
                    owners.Add(button, controller);
            }

            foreach (var bell in ControllerBell.Instances)
            {
                if (!bell.Ready) continue;
                var button = ClosestButton(bell.transform.position, controllers);
                bell.SetController(button);
                if (button) groups[owners[button]].Add(bell);
            }

            double now = ZNet.instance.GetTimeSeconds();
            foreach (var group in groups)
            {
                var members = buttons[group.Key];
                bool loop = IsLooping(members);
                group.Key.UpdateGroup(group.Value, members, now, loop);
                foreach (var button in members)
                    button.SetGlow(loop);
            }
        }

        private static BellController ClosestButton(Vector3 position, BellController[] controllers)
        {
            BellController closest = null;
            float nearest = float.PositiveInfinity;
            foreach (var controller in controllers)
            {
                float distance = (controller.transform.position - position).sqrMagnitude;
                if (distance > controller.linkRange * controller.linkRange || distance >= nearest)
                    continue;

                closest = controller;
                nearest = distance;
            }

            return closest;
        }

        private List<BellController> GetGroup(BellController[] controllers)
        {
            var group = new List<BellController> { this };
            if (!linkControllers) return group;
            for (int i = 0; i < group.Count; i++)
            {
                var current = group[i];
                foreach (var candidate in controllers)
                {
                    float range = Mathf.Min(current.controllerLinkRange, candidate.controllerLinkRange);
                    if (candidate.linkControllers && !group.Contains(candidate) &&
                        (candidate.transform.position - current.transform.position).sqrMagnitude <= range * range)
                        group.Add(candidate);
                }
            }

            return group;
        }

        private static bool IsLooping(List<BellController> group) =>
            group.OrderByDescending(button => button.view.GetZDO().GetLong(ToggleTimeKey))
                .ThenBy(button => button.Id, StringComparer.Ordinal).First().view.GetZDO().GetBool(LoopKey);

        internal bool Toggle()
        {
            if (!Ready || !PrivateArea.CheckAccess(transform.position)) return false;
            var group = GetGroup(Instances.Where(controller => controller.Ready).ToArray());
            var conductor = group.OrderBy(controller => controller.Id, StringComparer.Ordinal).First();
            conductor.view.InvokeRPC(ToggleRpc, view.GetZDO().m_uid);
            return true;
        }

        private void OnToggle(long sender, ZDOID buttonId)
        {
            if (!Ready || !view.IsOwner() || !ZNet.instance) return;
            var group = GetGroup(Instances.Where(controller => controller.Ready).ToArray());
            var button = group.Find(controller => controller.view.GetZDO().m_uid == buttonId);
            if (!button || group.Any(controller => string.CompareOrdinal(controller.Id, Id) < 0)) return;
            bool nearby = Player.GetAllPlayers().Any(player =>
            {
                var playerView = player.GetComponent<ZNetView>();
                return playerView && playerView.IsValid() && playerView.GetZDO().GetOwner() == sender &&
                    (player.transform.position - button.transform.position).sqrMagnitude <= ButtonUseRange * ButtonUseRange;
            });
            if (!nearby) return;

            var data = view.GetZDO();
            bool start = !IsLooping(group);
            long toggleTime = ToMilliseconds(ZNet.instance.GetTimeSeconds());
            foreach (var member in group)
                toggleTime = Math.Max(toggleTime, member.view.GetZDO().GetLong(ToggleTimeKey) + 1);
            data.Set(LoopKey, start);
            data.Set(ToggleTimeKey, toggleTime);
            data.Set(PendingKey, 0);
            data.Set(RoundKey, start ? ToMilliseconds(ZNet.instance.GetTimeSeconds() + NetworkLead) : 0L);
            if (button.click) view.InvokeRPC(ZRoutedRpc.Everybody, ClickRpc, buttonId);
        }

        private void OnClick(long sender, ZDOID buttonId)
        {
            if (!Ready || view.GetZDO().GetOwner() != sender) return;
            var button = GetGroup(Instances.Where(controller => controller.Ready).ToArray())
                .Find(controller => controller.view.GetZDO().m_uid == buttonId);
            if (button && button.click) button.click.PlayOneShot(button.click.clip);
        }

        private void UpdateGroup(List<ControllerBell> bells, List<BellController> buttons, double now, bool loop)
        {
            var data = view.GetZDO();
            long start = data.GetLong(RoundKey);
            var ordered = bells.OrderBy(bell => bell.Order).ThenBy(bell => bell.Id, StringComparer.Ordinal).ToArray();
            double duration = 0;
            for (int i = 0; i < ordered.Length; i++)
                duration = Math.Max(duration, i * StaggerSeconds + ordered[i].Duration);

            if (view.IsOwner())
            {
                int pending = data.GetInt(PendingKey) + ObserveArrivals(buttons, bells.Count > 0, loop);
                if (start == 0 || now >= start / 1000d + duration)
                {
                    start = ordered.Length > 0 && (loop || pending > 0) ? ToMilliseconds(now + NetworkLead) : 0;
                    if (start != 0 && !loop) pending--;
                    if (data.GetLong(RoundKey) != start) data.Set(RoundKey, start);
                }

                if (data.GetInt(PendingKey) != pending) data.Set(PendingKey, pending);
            }

            if (start == 0) return;
            for (int i = 0; i < ordered.Length; i++)
            {
                double elapsed = now - start / 1000d - i * StaggerSeconds;
                if (elapsed >= 0 && elapsed < ordered[i].Duration)
                    ordered[i].Scheduled(this, start, elapsed);
            }
        }

        private int ObserveArrivals(List<BellController> buttons, bool hasBells, bool loop)
        {
            if (!hasBells || !buttons.Any(button => button.detectPlayers))
            {
                inside.Clear();
                observed.Clear();
                return 0;
            }

            int entries = 0;
            var currentPlayers = new HashSet<long>();
            foreach (var player in Player.GetAllPlayers())
            {
                long id = player.GetPlayerID();
                currentPlayers.Add(id);
                bool wasObserved = !observed.Add(id);
                bool inRange = buttons.Any(button => button.detectPlayers &&
                    (player.transform.position - button.transform.position).sqrMagnitude <= button.detectionRange * button.detectionRange);
                if (inRange)
                {
                    if (inside.Add(id) && wasObserved && !loop) entries++;
                }
                else
                {
                    inside.Remove(id);
                }
            }

            observed.IntersectWith(currentPlayers);
            inside.IntersectWith(currentPlayers);
            return entries;
        }

        private static long ToMilliseconds(double time) => (long)(time * 1000);

        private void SetGlow(bool value)
        {
            if (glowInitialized && lit == value) return;
            glowInitialized = true;
            lit = value;
            emissionBlock ??= new MaterialPropertyBlock();
            foreach (var renderer in buttonRenderers)
            {
                if (!renderer) continue;
                renderer.GetPropertyBlock(emissionBlock);
                emissionBlock.SetColor(Emission, value ? new Color(0.10f, 0.38f, 1f) * 2f : Color.black);
                renderer.SetPropertyBlock(emissionBlock);
            }
        }
    }

    internal sealed class ControllerInteraction : MonoBehaviour, Interactable, Hoverable
    {
        [SerializeField] private BellController controller;

        internal void Configure(BellController value) => controller = value;
        public float GetHoverOffset() => 0;
        public string GetHoverName() => "Bell Controller";
        public string GetHoverText() => "Bell Controller\n[<color=yellow><b>E</b></color>] Toggle chime";
        public bool Interact(Humanoid user, bool hold, bool alt) => !hold && user is Player && controller && controller.Toggle();
        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    }
}
