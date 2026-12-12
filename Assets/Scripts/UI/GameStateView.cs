using EndlessRunner.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EndlessRunner.UI
{
    /// <summary>Base for UI panels that are shown only in specific game states.</summary>
    public abstract class GameStateView : MonoBehaviour
    {
        [SerializeField] protected GameManager gameManager;
        [SerializeField] private GameObject panel;

        protected bool IsShown => panel.activeSelf;

        protected virtual void OnEnable()
        {
            gameManager.StateChanged += HandleStateChanged;
            HandleStateChanged(gameManager.State);
        }

        protected virtual void OnDisable() => gameManager.StateChanged -= HandleStateChanged;

        protected abstract bool IsVisibleIn(GameState state);

        protected virtual void OnShown(GameState state) { }

        private void HandleStateChanged(GameState state)
        {
            // A selected button would also react to Space (jump) as a UI submit.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            bool visible = IsVisibleIn(state);
            panel.SetActive(visible);
            if (visible)
                OnShown(state);
        }
    }
}
