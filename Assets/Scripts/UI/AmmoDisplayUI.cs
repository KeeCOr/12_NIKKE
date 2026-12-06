using UnityEngine;
using UnityEngine.UI;

public class AmmoDisplayUI : MonoBehaviour {
    [SerializeField] private Text ammoText;

    public void Refresh(int current, int max) {
        if (ammoText != null) {ammoText.gameObject.SetActive(max>0);if(max>0)ammoText.text = $"{current}/{max}";}
    }
}
