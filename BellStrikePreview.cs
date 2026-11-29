using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Moonforged.Bells
{
    internal sealed class BellStrikePreview : MonoBehaviour
    {
        [SerializeField] private AnimationClip swing;
        [SerializeField] private AudioSource strike;
        [SerializeField] private int audioStartFrame;
        private PlayableGraph graph;
        private AnimationClipPlayable motion;
        private Animation legacyAnimation;
        private AnimationState legacyState;
        private bool playing;
        private BellRopeLength rope;
        internal float Duration => Mathf.Max(swing.length, (audioStartFrame - 1) / swing.frameRate + strike.clip.length);

        public void Configure(AnimationClip animationClip, AudioSource audioSource, int soundStartFrame)
        {
            swing = animationClip;
            strike = audioSource;
            audioStartFrame = soundStartFrame;
        }

        public bool TryStrike() => TryStrikeAfter(-0.1);

        internal bool TryStrikeAfter(double elapsed)
        {
            var view = GetComponent<ZNetView>();
            if (playing || !swing || !strike || !strike.clip || !view || !view.IsValid())
            {
                return false;
            }

            StartCoroutine(PlayRingSequence(AudioSettings.dspTime - elapsed));
            return true;
        }

        private IEnumerator PlayRingSequence(double started)
        {
            if (swing.legacy)
            {
                legacyAnimation = GetComponent<Animation>();
                if (!legacyAnimation)
                {
                    yield break;
                }

                legacyAnimation.enabled = true;
                legacyAnimation.playAutomatically = false;
                if (!legacyAnimation.GetClip(swing.name))
                {
                    legacyAnimation.AddClip(swing, swing.name);
                }

                legacyState = legacyAnimation[swing.name];
                legacyState.speed = 0f;
                legacyState.wrapMode = WrapMode.ClampForever;
                legacyAnimation.Play(swing.name);
            }
            else
            {
                var animator = GetComponent<Animator>() ?? gameObject.AddComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph = PlayableGraph.Create("Moonforged Bells");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                motion = AnimationClipPlayable.Create(graph, swing);
                motion.SetSpeed(0);
                AnimationPlayableOutput.Create(graph, "Bell", animator).SetSourcePlayable(motion);
                graph.Play();
            }

            playing = true;

            rope = GetComponent<BellRopeLength>();
            if (rope)
            {
                rope.SetRinging(true);
            }

            yield return PlayTimedStrike(started);

            SetPose(swing.length, extendRope: false);
            if (swing.legacy)
            {
                legacyAnimation.Stop();
                legacyAnimation.enabled = false;
            }
            else
            {
                graph.Destroy();
            }

            if (rope)
            {
                rope.ApplyExtension();
                rope.SetRinging(false);
            }

            playing = false;
        }

        private IEnumerator PlayTimedStrike(double started)
        {
            // Blender starts at frame 1, while the imported clip starts at time zero.
            double audioOffset = (audioStartFrame - 1) / (double)swing.frameRate;
            double audioStart = started + audioOffset;
            double scheduled = System.Math.Max(AudioSettings.dspTime + 0.02, audioStart);
            double seek = scheduled - audioStart;
            if (seek < strike.clip.length)
            {
                strike.time = (float)seek;
                strike.PlayScheduled(scheduled);
            }

            double duration = Duration;

            while (true)
            {
                double elapsed = AudioSettings.dspTime - started;
                SetPose(Mathf.Clamp((float)elapsed, 0f, swing.length));
                if (elapsed >= duration)
                {
                    yield break;
                }

                yield return null;
            }
        }

        private void SetPose(float time, bool extendRope = true)
        {
            if (rope)
            {
                rope.RemoveExtension();
            }

            if (swing.legacy)
            {
                legacyState.time = Mathf.Min(time, swing.length);
                legacyAnimation.Sample();
            }
            else
            {
                motion.SetTime(Mathf.Min(time, swing.length));
                graph.Evaluate(0f);
            }

            if (extendRope && rope)
            {
                rope.ApplyExtension(animatedPose: true);
            }
        }

        private void OnDisable()
        {
            if (!playing)
            {
                return;
            }

            StopAllCoroutines();
            strike.Stop();
            if (swing.legacy)
            {
                SetPose(0f, extendRope: false);
                legacyAnimation.Stop();
                legacyAnimation.enabled = false;
            }
            else if (graph.IsValid())
            {
                SetPose(0f, extendRope: false);
                graph.Destroy();
            }

            if (rope)
            {
                rope.ApplyExtension();
                rope.SetRinging(false);
            }

            playing = false;
        }
    }

    internal sealed class BellPreviewInteraction : MonoBehaviour, Interactable, Hoverable
    {
        [SerializeField] private BellStrikePreview bell;

        [SerializeField] private string displayName;
        [SerializeField] private string interactionLabel;
        [SerializeField] private ControllerBell linkedBell;
        private bool RemoteOnly => linkedBell && linkedBell.Linked;

        public void Configure(BellStrikePreview preview, string name, string label)
        {
            bell = preview;
            displayName = name;
            interactionLabel = label;
            linkedBell = preview.GetComponent<ControllerBell>();
        }

        public float GetHoverOffset() => 0f;

        public string GetHoverName() => displayName;

        public string GetHoverText() =>
            RemoteOnly ? $"{displayName}\nControlled by a nearby wall button"
                : $"{displayName}\n[<color=yellow><b>E</b></color>] {interactionLabel}";

        public bool Interact(Humanoid user, bool hold, bool alt) =>
            !hold && !RemoteOnly && user is Player && bell && PrivateArea.CheckAccess(bell.transform.position) && bell.TryStrike();

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    }
}
