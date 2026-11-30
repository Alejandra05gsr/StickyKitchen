using UnityEngine;

public class SelectOrder : MonoBehaviour
{
    public GameObject componentSelected;
    public float scaleFactor = 1.2f;

    private Vector3 normalSize;
    private Vector3 selectedSize;

    void Awake()
    {
        if (componentSelected == null)
            componentSelected = this.gameObject;

        normalSize = componentSelected.transform.localScale;
        selectedSize = normalSize * scaleFactor;
    }

    public void Highlight(bool isSelected)
    {
        componentSelected.transform.localScale = isSelected ? selectedSize : normalSize;
    }

    public void HideOrder()
    {
        // Restauramos escala por si la vuelves a activar en el futuro
        componentSelected.transform.localScale = normalSize;
        // Apagamos el objeto completo de la jerarquía
        componentSelected.SetActive(false);
    }
}