using UnityEngine;

namespace Moonforged.Bells
{
    internal sealed class BellRopeLength : MonoBehaviour
    {
        private const float MaximumDrop = 30f;
        private const float FloorClearance = 0.15f;
        private const float MinimumLength = 0.05f;

        [SerializeField] private MeshFilter ropeMesh;
        [SerializeField] private SkinnedMeshRenderer skinnedRope;
        [SerializeField] private Transform ropeRoot;
        [SerializeField] private bool preserveBend;
        private Transform[] ropeBones;
        private Vector3[] sampledBonePositions;
        private Vector3[] jointPositions;
        private bool bendApplied;
        private Transform rope;
        private BoxCollider ropeCollider;
        private Vector3 sampledScale;
        private float extension = 1f;
        private bool extensionApplied;
        private bool ringing;
        private Vector3 originalScale;
        private Vector3 topInMesh;
        private Vector3 bottomInMesh;
        private int lengthAxis;
        private RaycastHit[] hits = new RaycastHit[16];
        private ZNetView view;
        private bool ready;

        public void Configure(MeshFilter mesh)
        {
            ropeMesh = mesh;
        }

        public void Configure(SkinnedMeshRenderer mesh, Transform root, bool keepBend)
        {
            skinnedRope = mesh;
            ropeRoot = root;
            preserveBend = keepBend;
        }

        private void Start()
        {
            view = GetComponent<ZNetView>();
            if (!view || !view.IsValid() || !TryGetRopeBounds(out var bounds))
            {
                return;
            }

            originalScale = rope.localScale;

            // Identify the mesh's long axis independently of the FBX orientation.
            lengthAxis = 0;
            for (int axis = 1; axis < 3; axis++)
            {
                if (bounds.size[axis] > bounds.size[lengthAxis])
                {
                    lengthAxis = axis;
                }
            }

            var first = bounds.center;
            var second = bounds.center;
            first[lengthAxis] = bounds.min[lengthAxis];
            second[lengthAxis] = bounds.max[lengthAxis];
            bool firstIsHigher = rope.TransformPoint(first).y > rope.TransformPoint(second).y;
            topInMesh = firstIsHigher ? first : second;
            bottomInMesh = firstIsHigher ? second : first;
            if (skinnedRope)
            {
                // Use the rig origin so scaling leaves its attachment on the hammer fixed.
                topInMesh = Vector3.zero;
                float tip = bottomInMesh[lengthAxis];
                bottomInMesh = Vector3.zero;
                bottomInMesh[lengthAxis] = tip;
            }

            ready = true;
            InvokeRepeating(nameof(AdjustLength), 0f, 0.5f);
        }

        private bool TryGetRopeBounds(out Bounds bounds)
        {
            if (ropeMesh && ropeMesh.sharedMesh)
            {
                rope = ropeMesh.transform;
                bounds = ropeMesh.sharedMesh.bounds;
                return true;
            }

            bounds = default;
            if (!skinnedRope || !skinnedRope.sharedMesh)
            {
                return false;
            }

            var rootBone = skinnedRope.rootBone;
            var bones = skinnedRope.bones;
            rope = rootBone ? rootBone.parent : null;
            if (!rope || rope.name != "RopeRig" || bones.Length < 2 ||
                System.Array.Exists(bones, bone => !bone || !bone.IsChildOf(rope)))
            {
                return false;
            }

            // Rope_08 starts the last segment, one bone spacing short of the tip.
            var last = bones[bones.Length - 1].position;
            var previous = bones[bones.Length - 2].position;
            var tip = rope.InverseTransformPoint(last + (last - previous));
            bounds = new Bounds(Vector3.zero, Vector3.zero);
            bounds.Encapsulate(tip);
            ropeCollider = ropeRoot.GetComponent<BoxCollider>();
            if (preserveBend)
            {
                ropeBones = bones;
                sampledBonePositions = new Vector3[bones.Length];
                jointPositions = new Vector3[bones.Length];
            }

            skinnedRope.updateWhenOffscreen = true;
            return true;
        }

        public void SetRinging(bool value)
        {
            ringing = value;
        }

        public void RemoveExtension()
        {
            if (bendApplied)
            {
                for (int i = 1; i < ropeBones.Length; i++)
                {
                    ropeBones[i].localPosition = sampledBonePositions[i];
                }

                bendApplied = false;
            }

            if (extensionApplied)
            {
                rope.localScale = sampledScale;
                extensionApplied = false;
            }
        }

        public void ApplyExtension(bool animatedPose = false)
        {
            if (!ready || !skinnedRope || extensionApplied || extension == 1f)
            {
                return;
            }

            bool keepBend = animatedPose && ropeBones != null && extension > 1f;
            if (keepBend)
            {
                for (int i = 1; i < ropeBones.Length; i++)
                {
                    sampledBonePositions[i] = ropeBones[i].localPosition;
                    jointPositions[i] = rope.InverseTransformPoint(ropeBones[i].position);
                }
            }

            sampledScale = rope.localScale;
            var scale = sampledScale;
            scale[lengthAxis] *= extension;
            rope.localScale = scale;
            extensionApplied = true;

            if (keepBend)
            {
                // Axial scale flattens the bend. Restore some lateral travel
                // without changing the anchor or scaling up the rope's width.
                var anchor = rope.InverseTransformPoint(ropeBones[0].position);
                float lateralScale = Mathf.Sqrt(extension);
                for (int i = 1; i < ropeBones.Length; i++)
                {
                    var offset = jointPositions[i] - anchor;
                    float axialOffset = offset[lengthAxis];
                    offset *= lateralScale;
                    offset[lengthAxis] = axialOffset;
                    ropeBones[i].position = rope.TransformPoint(anchor + offset);
                }

                bendApplied = true;
            }
        }

        private void ResizeRopeCollider()
        {
            if (!ropeCollider)
            {
                return;
            }

            var colliderTransform = ropeCollider.transform;
            var top = colliderTransform.InverseTransformPoint(rope.TransformPoint(topInMesh));
            var bottom = colliderTransform.InverseTransformPoint(rope.TransformPoint(bottomInMesh));
            var size = ropeCollider.size;
            // The prefab's separate Rope collider runs along local Z.
            size.z = Mathf.Abs(top.z - bottom.z);
            ropeCollider.center = (top + bottom) * 0.5f;
            ropeCollider.size = size;
        }

        private void AdjustLength()
        {
            if (ringing)
            {
                return;
            }

            Vector3 top = rope.TransformPoint(topInMesh);
            float currentLength = top.y - rope.TransformPoint(bottomInMesh).y;
            if (currentLength < 0.001f)
            {
                return;
            }

            int count;
            do
            {
                count = Physics.RaycastNonAlloc(top, Vector3.down, hits, MaximumDrop,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (count == hits.Length)
                {
                    System.Array.Resize(ref hits, hits.Length * 2);
                }
                else
                {
                    break;
                }
            } while (true);

            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (!hit.transform.IsChildOf(transform) &&
                    !hit.collider.GetComponentInParent<Character>() && hit.distance < nearest)
                {
                    nearest = hit.distance;
                }
            }

            if (skinnedRope)
            {
                float unextendedLength = currentLength / extension;
                extension = float.IsPositiveInfinity(nearest)
                    ? 1f
                    : Mathf.Max(MinimumLength, nearest - FloorClearance) / unextendedLength;
                RemoveExtension();
                ApplyExtension();
                ResizeRopeCollider();
                return;
            }

            // Keep the authored length when there is no surface within reach.
            float target = currentLength * Mathf.Abs(originalScale[lengthAxis] / rope.localScale[lengthAxis]);
            if (!float.IsPositiveInfinity(nearest))
            {
                target = Mathf.Max(MinimumLength, nearest - FloorClearance);
            }

            if (Mathf.Abs(target - currentLength) < 0.005f)
            {
                return;
            }

            var scale = rope.localScale;
            scale[lengthAxis] *= target / currentLength;
            rope.localScale = scale;
            rope.position += top - rope.TransformPoint(topInMesh);
        }
    }
}
