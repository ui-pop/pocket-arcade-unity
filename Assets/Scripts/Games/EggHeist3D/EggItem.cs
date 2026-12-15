using UnityEngine;

namespace PocketArcade.Games.EggHeist3D
{
    public enum EggRarity
    {
        Common,
        Gold,
        Rainbow
    }

    /// <summary>
    /// 3D collectible egg with bobbing animation, rarity value, carry weight, and rainbow shimmer.
    /// </summary>
    public class EggItem : MonoBehaviour
    {
        public EggRarity Rarity { get; private set; }
        public int Points { get; private set; }
        public float SpeedMultiplier { get; private set; }
        public Vector3 HomePosition { get; private set; }
        public bool IsCarried { get; private set; }

        private Renderer _renderer;
        private float _bobOffset;

        public void Configure(EggRarity rarity, Vector3 homePos, Material mat)
        {
            Rarity = rarity;
            HomePosition = homePos;
            _bobOffset = Random.Range(0f, Mathf.PI * 2f);
            _renderer = GetComponent<Renderer>();
            if (_renderer != null) _renderer.material = mat;

            switch (rarity)
            {
                case EggRarity.Common:
                    Points = 100;
                    SpeedMultiplier = 0.94f;
                    break;
                case EggRarity.Gold:
                    Points = 300;
                    SpeedMultiplier = 0.85f;
                    break;
                case EggRarity.Rainbow:
                    Points = 600;
                    SpeedMultiplier = 0.78f;
                    break;
            }

            ReturnToNest();
        }

        public void AttachToCarryAnchor(Transform anchor)
        {
            IsCarried = true;
            transform.SetParent(anchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void ReturnToNest(Transform worldParent = null)
        {
            IsCarried = false;
            if (worldParent != null) transform.SetParent(worldParent, true);
            transform.position = HomePosition;
            transform.rotation = Quaternion.identity;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!IsCarried)
            {
                float bob = Mathf.Sin(Time.time * 3.0f + _bobOffset) * 0.18f;
                transform.position = HomePosition + new Vector3(0f, bob, 0f);
                transform.Rotate(0f, 65f * Time.deltaTime, 0f, Space.World);
            }

            if (Rarity == EggRarity.Rainbow && _renderer != null)
            {
                float hue = Mathf.Repeat(Time.time * 0.45f, 1f);
                Color c = Color.HSVToRGB(hue, 0.85f, 1f);
                _renderer.material.color = c;
                if (_renderer.material.HasProperty("_BaseColor")) _renderer.material.SetColor("_BaseColor", c);
                if (_renderer.material.HasProperty("_EmissionColor")) _renderer.material.SetColor("_EmissionColor", c * 0.55f);
            }
        }
    }
}
