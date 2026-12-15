using UnityEngine;

namespace PocketArcade.Core
{
    /// <summary>
    /// Metadata describing a minigame card in the Hub launcher.
    /// </summary>
    public class MiniGameInfo
    {
        public string Id;
        public string Title;
        public string Subtitle;
        public string Tag;
        public bool Is3D;
        public Color AccentColor;
        public string ControlsHint;
    }

    /// <summary>
    /// Common contract implemented by every minigame in Pocket Arcade.
    /// </summary>
    public interface IMiniGame
    {
        MiniGameInfo Info { get; }

        /// <summary>
        /// Initialize the game's 3D world and/or UI under the provided parent containers.
        /// </summary>
        void Initialize(GameManager manager, Transform worldRoot, RectTransform uiRoot);

        /// <summary>
        /// Called every frame while the minigame is active and not paused.
        /// </summary>
        void Tick(float deltaTime);

        /// <summary>
        /// Called every FixedUpdate while active and not paused.
        /// </summary>
        void FixedTick(float fixedDeltaTime);

        /// <summary>
        /// Restart the minigame from a fresh state.
        /// </summary>
        void Restart();

        /// <summary>
        /// Destroy all spawned objects and reset any modified global state.
        /// </summary>
        void Cleanup();
    }
}
