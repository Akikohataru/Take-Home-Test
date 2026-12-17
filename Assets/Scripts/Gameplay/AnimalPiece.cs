using System;
using System.Collections;
using System.Collections.Generic;
using BlockOut.Data;
using UnityEngine;

namespace BlockOut.Gameplay
{
    /// <summary>
    /// Visual side of one animal on the board: species, selection lift, slide and bump animations.
    /// Game rules live in BoardState / GameplayController.
    /// </summary>
    [DisallowMultipleComponent]
    public class AnimalPiece : MonoBehaviour
    {
        private static readonly int VertId = Animator.StringToHash("Vert");
        private static readonly int StateId = Animator.StringToHash("State");

        [SerializeField] private AnimalSpecies species;
        [SerializeField] private float selectLift = 0.08f;
        [SerializeField] private float exitShrinkDuration = 0.25f;

        private Animator animator;
        private float baseY;
        private Coroutine bumpRoutine;

        public AnimalSpecies Species => species;
        public GridPosition GridPosition { get; set; }
        public bool IsMoving { get; private set; }
        public bool IsSelected { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            if (animator != null) animator.applyRootMotion = false;
            baseY = transform.position.y;
        }

        public void SetSelected(bool selected)
        {
            if (IsMoving) selected = false;
            IsSelected = selected;
            var p = transform.position;
            p.y = baseY + (selected ? selectLift : 0f);
            transform.position = p;
        }

        /// <summary>Runs along the waypoints (XZ; height is kept), then optionally shrinks away.</summary>
        public IEnumerator SlideRoutine(IReadOnlyList<Vector3> waypoints, float speed, bool vanishAtEnd, Action onComplete)
        {
            if (bumpRoutine != null) { StopCoroutine(bumpRoutine); bumpRoutine = null; }
            IsMoving = true;
            IsSelected = false;
            SetLocomotion(true);

            foreach (var waypoint in waypoints)
            {
                var target = new Vector3(waypoint.x, baseY, waypoint.z);
                var flat = target - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(flat);
                while ((transform.position - target).sqrMagnitude > 1e-8f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
                    yield return null;
                }
            }

            SetLocomotion(false);

            if (vanishAtEnd)
            {
                var startScale = transform.localScale;
                for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(exitShrinkDuration, 0.01f))
                {
                    transform.localScale = startScale * (1f - t);
                    yield return null;
                }
                gameObject.SetActive(false);
                transform.localScale = startScale;
            }

            IsMoving = false;
            onComplete?.Invoke();
        }

        /// <summary>Short nudge showing the move is blocked.</summary>
        public void Bump(MoveDirection direction)
        {
            if (IsMoving || !isActiveAndEnabled) return;
            if (bumpRoutine != null) StopCoroutine(bumpRoutine);
            bumpRoutine = StartCoroutine(BumpRoutine(direction.ToWorldVector()));
        }

        private IEnumerator BumpRoutine(Vector3 direction)
        {
            var start = transform.position;
            const float duration = 0.18f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                transform.position = start + direction * (0.12f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            transform.position = start;
            bumpRoutine = null;
        }

        private void SetLocomotion(bool moving)
        {
            if (animator == null) return;
            animator.SetFloat(VertId, moving ? 1f : 0f);
            animator.SetFloat(StateId, moving ? 1f : 0f);
        }
    }
}
