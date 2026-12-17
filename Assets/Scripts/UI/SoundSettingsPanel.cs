using BlockOut.Audio;
using UnityEngine;
using UnityEngine.UI;
using static BlockOut.UI.UiFactory;

namespace BlockOut.UI
{
    /// <summary>
    /// A pop-up with Music and Effects volume sliders and a mute switch. Built from code into any
    /// canvas (the menu and the in-game HUD both use it). Settings are saved by the AudioManager.
    /// </summary>
    public class SoundSettingsPanel : MonoBehaviour
    {
        private Slider musicSlider, sfxSlider;
        private Text musicValue, sfxValue, muteLabel;
        private float nextPreviewTime;

        public bool IsOpen => gameObject.activeSelf;

        public static SoundSettingsPanel Create(Transform canvas)
        {
            var dim = CreateFullScreen(canvas, "Sound Settings", new Color(0, 0, 0, 0.4f));
            var panel = dim.AddComponent<SoundSettingsPanel>();
            panel.Build();
            dim.SetActive(false);
            return panel;
        }

        public void Open()
        {
            Refresh();
            gameObject.SetActive(true);
            transform.SetAsLastSibling(); // above everything else on the canvas
        }

        public void Close() => gameObject.SetActive(false);

        private void Build()
        {
            var opaque = PanelColor;
            opaque.a = 1f; // solid, so the screen behind does not show through the text
            var box = CreatePanel(transform, "Box", opaque);
            Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 380));
            var b = box.transform;

            var title = CreateText(b, "Title", 42, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.text = "Sound";
            title.color = Color.white;
            Anchor(title, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(500, 56));

            musicSlider = Row(b, "Music", -110, out musicValue);
            musicSlider.onValueChanged.AddListener(v =>
            {
                AudioManager.SetMusicVolume(v);
                musicValue.text = Percent(v);
            });

            sfxSlider = Row(b, "Effects", -180, out sfxValue);
            sfxSlider.onValueChanged.AddListener(v =>
            {
                AudioManager.SetSfxVolume(v);
                sfxValue.text = Percent(v);
                // Let the player hear the new level, without a burst of sounds while dragging.
                if (Time.unscaledTime >= nextPreviewTime)
                {
                    nextPreviewTime = Time.unscaledTime + 0.2f;
                    AudioManager.Play(Sfx.Move);
                }
            });

            var mute = CreateButton(b, "Mute", () =>
            {
                AudioManager.SetMuted(!AudioManager.Muted);
                Refresh();
            }, out muteLabel);
            Anchor(mute, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-115, 30), new Vector2(200, 58));

            var close = CreateButton(b, "Close", Close);
            Anchor(close, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(115, 30), new Vector2(200, 58));
        }

        private static Slider Row(Transform parent, string label, float y, out Text valueText)
        {
            var name = CreateText(parent, label + " Label", 28, TextAnchor.MiddleLeft, FontStyle.Bold);
            name.text = label;
            name.color = new Color(1f, 0.92f, 0.8f);
            Anchor(name, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(36, y), new Vector2(130, 44));

            var slider = CreateSlider(parent, label + " Slider", 1f);
            Anchor(slider, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(170, y), new Vector2(260, 40));

            valueText = CreateText(parent, label + " Value", 26, TextAnchor.MiddleRight, FontStyle.Bold);
            valueText.color = Color.white;
            Anchor(valueText, new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-36, y), new Vector2(90, 44));
            return slider;
        }

        private void Refresh()
        {
            musicSlider.SetValueWithoutNotify(AudioManager.MusicVolume);
            sfxSlider.SetValueWithoutNotify(AudioManager.SfxVolume);
            musicValue.text = Percent(AudioManager.MusicVolume);
            sfxValue.text = Percent(AudioManager.SfxVolume);
            muteLabel.text = AudioManager.Muted ? "Unmute" : "Mute";
        }

        private static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";
    }
}
