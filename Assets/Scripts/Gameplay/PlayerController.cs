using System.Collections.Generic;
using UnityEngine;

namespace MazeGame.Gameplay
{
    /// <summary>
    /// Kinematic player movement with simple AABB collision against the maze
    /// walls. Moving one axis at a time and resolving overlaps per axis gives
    /// smooth wall-sliding and can never tunnel through a wall at high speed,
    /// which keeps movement predictable without a physics setup.
    /// </summary>
    public sealed class PlayerController : MonoBehaviour
    {
        private const float Radius = 0.32f;

        private IReadOnlyList<WallBox> _walls = new List<WallBox>();
        private float _speed = 7.5f;
        private float _halfWidth;
        private float _halfDepth;
        private Transform _body;

        public Vector3 Position => transform.position;

        public static PlayerController Create(Transform parent)
        {
            var root = new GameObject("Player");
            root.transform.SetParent(parent, false);

            var controller = root.AddComponent<PlayerController>();
            controller.BuildBody();
            return controller;
        }

        public void Configure(IReadOnlyList<WallBox> walls, float speed, float halfWidth, float halfDepth)
        {
            _walls = walls;
            _speed = speed;
            _halfWidth = halfWidth;
            _halfDepth = halfDepth;
        }

        public void Teleport(Vector3 position)
        {
            transform.position = new Vector3(position.x, 0f, position.z);
            if (_body != null) _body.localRotation = Quaternion.identity;
        }

        /// <param name="input">Desired direction; magnitude above 1 is clamped.</param>
        public void Move(Vector2 input, float deltaTime)
        {
            if (input.sqrMagnitude > 1f) input = input.normalized;
            if (input.sqrMagnitude < 0.0001f) return;

            Vector3 position = transform.position;
            position.x = MoveAxis(position.x, input.x * _speed * deltaTime, position.z, isXAxis: true);
            position.z = MoveAxis(position.z, input.y * _speed * deltaTime, position.x, isXAxis: false);

            position.x = Mathf.Clamp(position.x, -_halfWidth + Radius, _halfWidth - Radius);
            position.z = Mathf.Clamp(position.z, -_halfDepth + Radius, _halfDepth - Radius);
            transform.position = position;

            // Face the movement direction, with a gentle bob while moving.
            Vector3 facing = new Vector3(input.x, 0f, input.y);
            if (_body != null && facing.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(facing, Vector3.up);
                _body.localRotation = Quaternion.Slerp(_body.localRotation, target, 14f * deltaTime);
                float bob = Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.07f;
                _body.localPosition = new Vector3(0f, bob, 0f);
            }
        }

        private float MoveAxis(float value, float delta, float otherAxisValue, bool isXAxis)
        {
            if (Mathf.Approximately(delta, 0f)) return value;

            float next = value + delta;
            foreach (WallBox wall in _walls)
            {
                float min = isXAxis ? wall.MinX : wall.MinZ;
                float max = isXAxis ? wall.MaxX : wall.MaxZ;
                float otherMin = isXAxis ? wall.MinZ : wall.MinX;
                float otherMax = isXAxis ? wall.MaxZ : wall.MaxX;

                bool overlapsOther = otherAxisValue + Radius > otherMin &&
                                     otherAxisValue - Radius < otherMax;
                if (!overlapsOther) continue;

                bool overlapsAxis = next + Radius > min && next - Radius < max;
                if (!overlapsAxis) continue;

                next = delta > 0f ? min - Radius : max + Radius;
            }

            return next;
        }

        private void BuildBody()
        {
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            Material bodyMaterial = MakeMaterial(new Color(0.96f, 0.38f, 0.32f));
            Material capMaterial = MakeMaterial(new Color(0.98f, 0.80f, 0.25f), emission: 0.35f);
            Material eyeMaterial = MakeMaterial(new Color(0.08f, 0.08f, 0.12f));

            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "Capsule";
            capsule.transform.SetParent(_body, false);
            capsule.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            capsule.transform.localScale = new Vector3(0.64f, 0.55f, 0.64f);
            capsule.GetComponent<Renderer>().sharedMaterial = bodyMaterial;
            Destroy(capsule.GetComponent<Collider>());

            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "Cap";
            cap.transform.SetParent(_body, false);
            cap.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            cap.transform.localScale = new Vector3(0.52f, 0.30f, 0.52f);
            cap.GetComponent<Renderer>().sharedMaterial = capMaterial;
            Destroy(cap.GetComponent<Collider>());

            // Eyes on the +Z face so the facing direction is always readable.
            foreach (float x in new[] { -0.14f, 0.14f })
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = "Eye";
                eye.transform.SetParent(_body, false);
                eye.transform.localPosition = new Vector3(x, 0.86f, 0.29f);
                eye.transform.localScale = Vector3.one * 0.11f;
                eye.GetComponent<Renderer>().sharedMaterial = eyeMaterial;
                Destroy(eye.GetComponent<Collider>());
            }
        }

        private static Material MakeMaterial(Color color, float emission = 0f)
        {
            var material = new Material(Shader.Find("Standard")) { color = color };
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            return material;
        }
    }
}
