// ECHO VAULT - loops a few sprite frames (Echo flicker, exit pulse, laser, static floor).
using UnityEngine;

namespace EchoVault
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFlipbook : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 4f;

        SpriteRenderer spriteRenderer;
        float time;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (frames == null || frames.Length == 0) return;
            time += Time.deltaTime;
            int i = (int)(time * fps) % frames.Length;
            if (frames[i] != null) spriteRenderer.sprite = frames[i];
        }
    }
}
