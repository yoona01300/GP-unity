using UnityEngine;
using UnityEngine.UI;

namespace MiningGame.V3.Runtime
{
    [RequireComponent(typeof(Image))]
    public class CaveButtonStyle : MonoBehaviour
    {
        private void Awake()
        {
            Image img = GetComponent<Image>();
            img.sprite = CaveArt.RoundedButton();
            img.type = Image.Type.Sliced;
        }
    }
}
