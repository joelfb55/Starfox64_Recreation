using System;
using UnityEngine;
using UnityEngine.UI;

public class SubMenuBase : MonoBehaviour{
    [Header("Referencias Super Clase")]
    [SerializeField] protected Selectable firstSelected; // Primer elemento a enfocar
    [SerializeField] protected Button backButton;

    public event Action OnCloseRequested;
    public Selectable FirstSelected => firstSelected;


    protected virtual void Awake(){
        if (backButton != null){
            backButton.onClick.AddListener(() =>{ OnCloseRequested?.Invoke();});
        }
    }


    public virtual void Open(){ gameObject.SetActive(true);}
    public virtual void Close() { gameObject.SetActive(false);}


    public virtual bool CanCloseOnCancel(){ return true;}

}
