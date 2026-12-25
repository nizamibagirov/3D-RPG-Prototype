using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>One choice in the order window: a picture, a name and how many can be ordered.</summary>
    public class OrderOptionView : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Image icon;
        public TextMeshProUGUI title;
        public TextMeshProUGUI hint;
        public Sprite normalLook, chosenLook;
        public Color normalText = Color.black, chosenText = Color.white;

        public void Show(Sprite picture, string label, string note, bool chosen)
        {
            icon.sprite = picture;
            UIHelper.SetActive(icon.gameObject, picture != null);
            UIHelper.SetText(title, label);
            UIHelper.SetText(hint, note);

            background.sprite = chosen ? chosenLook : normalLook;
            Color ink = chosen ? chosenText : normalText;
            title.color = ink;
            ink.a = 0.8f;
            hint.color = ink;
        }
    }
}
