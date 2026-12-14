using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Daftar benda langit yang bisa digeser dengan jari atau dengan tombol kiri/kanan.
    /// Dipasang di objek yang sama dengan ScrollRect supaya geseran jari membatalkan animasi tombol.
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class BodySelectorPanel : MonoBehaviour, IBeginDragHandler, IScrollHandler
    {
        [SerializeField] private Button leftButton;
        [SerializeField] private Button rightButton;
        [Tooltip("Jarak antarkotak.")]
        [SerializeField] private float itemSpacing = 214.4f;
        [Tooltip("Jumlah kotak yang bergeser sekali klik.")]
        [SerializeField] private int itemsPerClick = 4;
        [SerializeField] private float slideSeconds = 0.4f;

        private ScrollRect scroll;
        private BodySelectorItem[] items;
        private float from, to, time;

        /// <summary>bodyId kotak yang diklik.</summary>
        public event Action<string> ItemClicked;

        public BodySelectorItem[] Items => items;
        public bool IsSliding { get; private set; }
        /// <summary>Geseran daftar dari posisi awal (0 = Matahari di ujung kiri).</summary>
        public float Offset => -scroll.content.anchoredPosition.x;
        public float MaxOffset => Mathf.Max(0f, scroll.content.rect.width - scroll.viewport.rect.width);

        private void Awake()
        {
            scroll = GetComponent<ScrollRect>();
            items = scroll.content.GetComponentsInChildren<BodySelectorItem>(true);
            foreach (var item in items)
            {
                var id = item.Body.bodyId;
                item.Button.onClick.AddListener(() => ItemClicked?.Invoke(id));
            }
            leftButton.onClick.AddListener(() => Slide(-1));
            rightButton.onClick.AddListener(() => Slide(1));
        }

        private void Slide(int direction)
        {
            from = Offset;
            to = Mathf.Clamp((IsSliding ? to : from) + direction * itemsPerClick * itemSpacing, 0f, MaxOffset);
            time = 0f;
            IsSliding = true;
            scroll.StopMovement();
        }

        private void LateUpdate()
        {
            if (IsSliding)
            {
                time += Time.unscaledDeltaTime;
                float t = slideSeconds > 0f ? Mathf.Clamp01(time / slideSeconds) : 1f;
                var position = scroll.content.anchoredPosition;
                position.x = -Mathf.SmoothStep(from, to, t);
                scroll.content.anchoredPosition = position;
                if (t >= 1f) IsSliding = false;
            }
            float goal = IsSliding ? to : Offset;
            leftButton.interactable = goal > 1f;
            rightButton.interactable = goal < MaxOffset - 1f;
        }

        public void OnBeginDrag(PointerEventData eventData) => IsSliding = false;
        public void OnScroll(PointerEventData eventData) => IsSliding = false;
    }
}
