using UnityEngine;

public class GameManager : MonoBehaviour{
    private void Awake(){
        GameInput.Instance.SwitchToGameplayControls();
    }
}
