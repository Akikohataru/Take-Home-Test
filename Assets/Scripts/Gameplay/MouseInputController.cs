using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BlockOut.Gameplay
{
    /// <summary>
    /// Mouse / touch control: press on an animal and drag toward a direction, release to slide.
    /// A short click selects the animal; then arrow keys or WASD also move it.
    /// </summary>
    [DisallowMultipleComponent]
    public class MouseInputController : MonoBehaviour
    {
        [SerializeField] private Camera inputCamera;
        [SerializeField] private GameplayController gameplay;
        [Tooltip("Minimum drag distance in pixels for a slide.")]
        [SerializeField] private float minDragPixels = 25f;
        [SerializeField] private LayerMask raycastMask = ~0;

        private AnimalPiece selected;
        private Vector2 pressPosition;
        private bool pressedOnAnimal;

        public AnimalPiece Selected => selected;
        /// <summary>Raised when the player picks up an animal.</summary>
        public event System.Action<AnimalPiece> AnimalSelected;

        private void Awake()
        {
            if (inputCamera == null) inputCamera = Camera.main;
            if (gameplay == null) gameplay = FindAnyObjectByType<GameplayController>();
        }

        private void Update()
        {
            if (gameplay == null || inputCamera == null) return;
            if (!gameplay.IsPlaying)
            {
                pressedOnAnimal = false;
                if (!ReferenceEquals(selected, null)) Select(null);
                return;
            }

            var pointer = Pointer.current;
            if (pointer != null)
            {
                if (pointer.press.wasPressedThisFrame) OnPress(pointer.position.ReadValue());
                else if (pointer.press.wasReleasedThisFrame) OnRelease(pointer.position.ReadValue());
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && selected != null && !gameplay.IsBusy)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) MoveSelected(MoveDirection.Up);
                else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) MoveSelected(MoveDirection.Down);
                else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) MoveSelected(MoveDirection.Left);
                else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) MoveSelected(MoveDirection.Right);
            }
        }

        /// <summary>Returns the animal under a screen position, or null.</summary>
        public AnimalPiece PickAnimal(Vector2 screenPosition)
        {
            var ray = inputCamera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out var hit, 500f, raycastMask, QueryTriggerInteraction.Collide))
                return hit.collider.GetComponentInParent<AnimalPiece>();
            return null;
        }

        /// <summary>
        /// Picks the board direction whose on-screen projection best matches the drag,
        /// so dragging follows what the player sees from the isometric camera.
        /// </summary>
        public static MoveDirection ScreenDeltaToDirection(Camera camera, Vector2 screenDelta, Vector3 worldOrigin)
        {
            var best = MoveDirection.Up;
            float bestDot = float.NegativeInfinity;
            var origin = (Vector2)camera.WorldToScreenPoint(worldOrigin);
            var drag = screenDelta.normalized;
            foreach (var direction in MoveDirectionExtensions.All)
            {
                var screenDir = ((Vector2)camera.WorldToScreenPoint(worldOrigin + direction.ToWorldVector()) - origin).normalized;
                float dot = Vector2.Dot(screenDir, drag);
                if (dot > bestDot) { bestDot = dot; best = direction; }
            }
            return best;
        }

        private void OnPress(Vector2 screenPosition)
        {
            pressedOnAnimal = false;
            if (gameplay.IsBusy) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return; // a HUD button
            var piece = PickAnimal(screenPosition);
            Select(piece);
            if (piece == null) return;
            pressedOnAnimal = true;
            pressPosition = screenPosition;
        }

        private void OnRelease(Vector2 screenPosition)
        {
            if (!pressedOnAnimal || selected == null) return;
            pressedOnAnimal = false;
            var delta = screenPosition - pressPosition;
            if (delta.magnitude < minDragPixels) return; // a click: keep the animal selected for keyboard moves
            MoveSelected(ScreenDeltaToDirection(inputCamera, delta, selected.transform.position));
        }

        private void MoveSelected(MoveDirection direction)
        {
            var piece = selected;
            Select(null);
            gameplay.TryMove(piece, direction);
        }

        private void Select(AnimalPiece piece)
        {
            if (ReferenceEquals(selected, piece)) return;
            if (selected != null) selected.SetSelected(false); // skipped when the piece was destroyed by a restart
            selected = piece;
            if (selected != null)
            {
                selected.SetSelected(true);
                AnimalSelected?.Invoke(selected);
            }
        }
    }
}
