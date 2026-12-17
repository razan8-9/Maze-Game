using System.Collections.Generic;
using MazeGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MazeGame.Gameplay
{
    /// <summary>
    /// Game orchestration: bootstraps itself into any scene, generates a
    /// seeded maze, runs the timer/star/win loop and drives the camera.
    ///
    /// Because of the RuntimeInitializeOnLoadMethod below, the project needs
    /// no authored scene: create a new empty scene in Unity, press Play, and
    /// the game builds itself. Attaching this component to a GameObject in a
    /// scene also works; the bootstrap detects the existing instance.
    /// </summary>
    public sealed class MazeGame : MonoBehaviour
    {
        private static readonly Color SkyColor = new Color(0.07f, 0.10f, 0.18f);
        private static readonly Color GroundColor = new Color(0.09f, 0.12f, 0.19f);

        private MazeDifficulty _difficulty = MazeDifficulty.Medium;
        private int _seed;
        private BuiltMaze _built;
        private GameObject _mazeRoot;
        private PlayerController _player;
        private MazeHud _hud;
        private Camera _camera;
        private AudioSource _audio;

        private float _elapsed;
        private bool _running;
        private bool _overviewCamera;
        private int _starsCollected;
        private readonly HashSet<GameObject> _collectedStars = new HashSet<GameObject>();

        private bool _dragging;
        private Vector2 _dragStart;
        private Vector2 _dragInput;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindObjectOfType<MazeGame>() != null) return;
            new GameObject("MazeGame").AddComponent<MazeGame>();
        }

        private void Awake()
        {
            SetupEnvironment();
            _hud = MazeHud.Create(transform);
            _hud.DifficultyChosen += difficulty => StartMaze(difficulty, RandomSeed());
            _hud.NewMazeRequested += () => StartMaze(_difficulty, RandomSeed());
            _hud.RestartRequested += () => StartMaze(_difficulty, _seed);
            _hud.CameraToggleRequested += ToggleCamera;

            _player = PlayerController.Create(transform);
            StartMaze(_difficulty, RandomSeed());
        }

        private void Update()
        {
            HandleKeyboardShortcuts();

            if (_running)
            {
                _elapsed += Time.deltaTime;
                _hud.SetTimer(_elapsed);
                _player.Move(ReadMovementInput(), Time.deltaTime);
                CheckStars();
                CheckExit();
            }

            AnimatePickups();
            UpdateCamera();
        }

        private void StartMaze(MazeDifficulty difficulty, int seed)
        {
            _difficulty = difficulty;
            _seed = seed;
            MazeSettings settings = MazeSettings.For(difficulty);

            if (_mazeRoot != null) Destroy(_mazeRoot);
            _mazeRoot = new GameObject("Maze");
            _mazeRoot.transform.SetParent(transform, false);

            MazeGrid grid = MazeGenerator.Generate(settings.Width, settings.Height, seed);
            _built = MazeBuilder.Build(grid, settings.StarCount, _mazeRoot.transform);

            _player.Configure(_built.Walls, settings.PlayerSpeed, _built.HalfWidth, _built.HalfDepth);
            _player.Teleport(_built.StartPosition);

            _elapsed = 0f;
            _starsCollected = 0;
            _collectedStars.Clear();
            _running = true;

            _hud.HideWin();
            _hud.SetSeed(seed, difficulty);
            _hud.SetTimer(0f);
            _hud.SetStars(0, _built.Stars.Count);
            SnapCameraToPlayer();
        }

        private void Win()
        {
            _running = false;

            string bestKey = $"MazeGame.BestTime.{_difficulty}";
            float best = PlayerPrefs.GetFloat(bestKey, 0f);
            bool isNewBest = best <= 0f || _elapsed < best;
            if (isNewBest)
            {
                best = _elapsed;
                PlayerPrefs.SetFloat(bestKey, best);
                PlayerPrefs.Save();
            }

            PlayTone(660f, 0.22f);
            PlayTone(880f, 0.28f);
            SpawnBurst(_built.ExitPosition + Vector3.up, new Color(0.35f, 1f, 0.55f), 70);
            _hud.ShowWin(_elapsed, _starsCollected, _built.Stars.Count, best, isNewBest);
        }

        private void CheckStars()
        {
            foreach (GameObject star in _built.Stars)
            {
                if (_collectedStars.Contains(star)) continue;
                Vector3 delta = _player.Position - star.transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.65f * 0.65f) continue;

                _collectedStars.Add(star);
                _starsCollected++;
                _hud.SetStars(_starsCollected, _built.Stars.Count);
                SpawnBurst(star.transform.position, new Color(1f, 0.80f, 0.25f), 28);
                PlayTone(990f, 0.10f);
                star.SetActive(false);
            }
        }

        private void CheckExit()
        {
            Vector3 delta = _player.Position - _built.ExitPosition;
            delta.y = 0f;
            if (delta.sqrMagnitude <= 0.7f * 0.7f) Win();
        }

        private void AnimatePickups()
        {
            if (_built == null) return;

            foreach (GameObject star in _built.Stars)
            {
                if (!star.activeSelf) continue;
                star.transform.Rotate(0f, 140f * Time.deltaTime, 0f, Space.World);
                Vector3 position = star.transform.position;
                position.y = 0.75f + Mathf.Sin(Time.time * 2.6f + position.x) * 0.10f;
                star.transform.position = position;
            }

            if (_built.ExitPortal != null)
            {
                Transform orb = _built.ExitPortal.transform.Find("ExitOrb");
                if (orb != null)
                {
                    float scale = 0.55f + Mathf.Sin(Time.time * 3.2f) * 0.07f;
                    orb.localScale = Vector3.one * scale;
                }
            }
        }

        private Vector2 ReadMovementInput()
        {
            var keyboard = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"));
            if (keyboard.sqrMagnitude > 0.001f) return keyboard;

            UpdateDragInput();
            return _dragInput;
        }

        /// <summary>
        /// Touch/mouse drag steering: drag in the direction you want to move.
        /// Drags that start on a HUD button are ignored so UI stays clickable.
        /// </summary>
        private void UpdateDragInput()
        {
            _dragInput = Vector2.zero;

            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began && !IsPointerOverUi(touch.fingerId))
                {
                    _dragging = true;
                    _dragStart = touch.position;
                }
                else if (_dragging &&
                         (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary))
                {
                    _dragInput = DragVector(touch.position);
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    _dragging = false;
                }
                return;
            }

            if (Input.GetMouseButtonDown(0) && !IsPointerOverUi(-1))
            {
                _dragging = true;
                _dragStart = Input.mousePosition;
            }
            else if (_dragging && Input.GetMouseButton(0))
            {
                _dragInput = DragVector(Input.mousePosition);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                _dragging = false;
            }
        }

        private Vector2 DragVector(Vector2 currentPosition)
        {
            Vector2 delta = currentPosition - _dragStart;
            const float deadZonePixels = 18f;
            if (delta.magnitude < deadZonePixels) return Vector2.zero;
            return Vector2.ClampMagnitude(delta / 90f, 1f);
        }

        private static bool IsPointerOverUi(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return fingerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(fingerId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        private void HandleKeyboardShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.R)) StartMaze(_difficulty, _seed);
            else if (Input.GetKeyDown(KeyCode.N)) StartMaze(_difficulty, RandomSeed());
            else if (Input.GetKeyDown(KeyCode.C)) ToggleCamera();
            else if (Input.GetKeyDown(KeyCode.Alpha1)) StartMaze(MazeDifficulty.Easy, RandomSeed());
            else if (Input.GetKeyDown(KeyCode.Alpha2)) StartMaze(MazeDifficulty.Medium, RandomSeed());
            else if (Input.GetKeyDown(KeyCode.Alpha3)) StartMaze(MazeDifficulty.Hard, RandomSeed());
        }

        private void ToggleCamera() => _overviewCamera = !_overviewCamera;

        private void UpdateCamera()
        {
            if (_camera == null || _built == null) return;

            Vector3 targetPosition;
            Vector3 lookAt;

            if (_overviewCamera)
            {
                float height = Mathf.Max(_built.HalfWidth, _built.HalfDepth) * 2.15f;
                targetPosition = new Vector3(0f, height, -_built.HalfDepth * 0.55f);
                lookAt = Vector3.zero;
            }
            else
            {
                targetPosition = _player.Position + new Vector3(0f, 13.5f, -8.5f);
                lookAt = _player.Position + new Vector3(0f, 0f, 1.6f);
            }

            float blend = 1f - Mathf.Exp(-5f * Time.deltaTime);
            _camera.transform.position = Vector3.Lerp(_camera.transform.position, targetPosition, blend);
            Quaternion targetRotation = Quaternion.LookRotation(lookAt - _camera.transform.position, Vector3.up);
            _camera.transform.rotation = Quaternion.Slerp(_camera.transform.rotation, targetRotation, blend);
        }

        private void SnapCameraToPlayer()
        {
            if (_camera == null || _player == null) return;
            _camera.transform.position = _player.Position + new Vector3(0f, 13.5f, -8.5f);
            _camera.transform.LookAt(_player.Position + new Vector3(0f, 0f, 1.6f));
        }

        private void SetupEnvironment()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                cameraObject.transform.SetParent(transform, false);
                _camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = SkyColor;
            _camera.fieldOfView = 55f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.60f, 0.72f);

            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(transform, false);
            sunObject.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(transform, false);
            ground.transform.localScale = new Vector3(30f, 1f, 30f);
            ground.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            var groundMaterial = new Material(Shader.Find("Standard")) { color = GroundColor };
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
            Destroy(ground.GetComponent<Collider>());

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
        }

        /// <summary>Small procedural sine blips, so the project needs no audio assets.</summary>
        private void PlayTone(float frequency, float duration)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = 1f - i / (float)sampleCount;
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.22f * envelope;
            }

            AudioClip clip = AudioClip.Create("Tone", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            _audio.PlayOneShot(clip);
            Destroy(clip, duration + 0.5f);
        }

        private void SpawnBurst(Vector3 position, Color color, int count)
        {
            var burstObject = new GameObject("Burst");
            burstObject.transform.position = position;
            ParticleSystem particles = burstObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particles.main;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = 0.55f;
            main.startSpeed = 3.2f;
            main.startSize = 0.14f;
            main.startColor = color;
            main.gravityModifier = 0.6f;
            main.maxParticles = count;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            ParticleSystemRenderer renderer = burstObject.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Particles/Standard Unlit"))
            {
                color = color
            };

            particles.Play();
            Destroy(burstObject, 1.4f);
        }

        private static int RandomSeed() => Random.Range(1, int.MaxValue);
    }
}
