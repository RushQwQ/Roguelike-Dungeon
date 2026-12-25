
using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;

    private float currentHealth;

    [Header("受击反馈")]
    [SerializeField] private float hitDuration = 0.2f;
    [SerializeField] private float hitAnimationFps = 15f;
    [SerializeField] private float shakeDuration = 0.15f;
    [SerializeField] private float shakeStrength = 0.12f;
    [SerializeField] private Color hitColor = new Color(1f, 0.15f, 0.1f);

    private Transform visual;
    private MeshRenderer visualRenderer;
    private MaterialPropertyBlock colorBlock;
    private Color[] baseColors;
    private int[] colorProperties;
    private CameraFollow cameraFollow;
    private float hitStart = -1f;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    public static event Action OnPlayerDied;

    private void Awake()
    {
        // 将显示网格与玩家刚体分开，动画只作用于显示网格。
        MeshFilter sourceMesh = GetComponent<MeshFilter>();
        MeshRenderer sourceRenderer = GetComponent<MeshRenderer>();
        if (sourceMesh != null && sourceRenderer != null)
        {
            GameObject visualObject = new GameObject("Player Hit Visual");
            visual = visualObject.transform;
            visual.SetParent(transform, false);
            visualObject.AddComponent<MeshFilter>().sharedMesh = sourceMesh.sharedMesh;
            visualRenderer = visualObject.AddComponent<MeshRenderer>();
            visualRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
            visualRenderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
            visualRenderer.receiveShadows = sourceRenderer.receiveShadows;
            sourceRenderer.enabled = false;

            Material[] materials = visualRenderer.sharedMaterials;
            baseColors = new Color[materials.Length];
            colorProperties = new int[materials.Length];
            colorBlock = new MaterialPropertyBlock();
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null) continue;
                string property = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                if (!material.HasProperty(property)) continue;
                colorProperties[i] = Shader.PropertyToID(property);
                baseColors[i] = material.GetColor(property);
            }
        }

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
            cameraFollow = mainCamera.GetComponent<CameraFollow>();
    }

    private void Update()
    {
        if (hitStart < 0f) return;
        float elapsed = Time.time - hitStart;
        if (elapsed >= hitDuration)
        {
            ResetHitVisual();
            return;
        }

        // 按固定帧率采样短动画，保持动作有清晰的帧变化。
        float fps = Mathf.Max(1f, hitAnimationFps);
        int frame = Mathf.FloorToInt(elapsed * fps);
        float progress = Mathf.Clamp01((frame / fps) / hitDuration);
        float pulse = Mathf.Sin((1f - progress) * Mathf.PI * 0.75f);
        if (visual != null)
        {
            visual.localScale = new Vector3(1f + 0.04f * pulse, 1f - 0.15f * pulse, 1f + 0.08f * pulse);
            visual.localRotation = Quaternion.Euler(-12f * pulse, 0f, 5f * pulse);
        }
        if (visualRenderer != null)
        {
            float flash = frame % 2 == 0 ? 1f : 0.25f;
            for (int i = 0; i < colorProperties.Length; i++)
            {
                if (colorProperties[i] == 0) continue;
                colorBlock.Clear();
                colorBlock.SetColor(colorProperties[i], Color.Lerp(baseColors[i], hitColor, flash * (1f - progress)));
                visualRenderer.SetPropertyBlock(colorBlock, i);
            }
        }
    }

    private void ResetHitVisual()
    {
        hitStart = -1f;
        if (visual != null)
        {
            visual.localScale = Vector3.one;
            visual.localRotation = Quaternion.identity;
        }
        if (visualRenderer != null)
            for (int i = 0; i < colorProperties.Length; i++)
                visualRenderer.SetPropertyBlock(null, i);
    }

    private void OnDisable()
    {
        ResetHitVisual();
    }

    void Start()
    {
        currentHealth = maxHealth;
        Debug.Log("玩家生命值：" + currentHealth);
    }

    public void TakeDamage(float damage)
    {
        if (currentHealth <= 0f || damage <= 0f) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0f, currentHealth);
        if (hitDuration > 0f)
            hitStart = Time.time;
        if (cameraFollow != null)
            cameraFollow.Shake(shakeDuration, shakeStrength);

        Debug.Log("玩家受到 " + damage +
                  " 点伤害，剩余生命值：" + currentHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (currentHealth <= 0f) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);

        Debug.Log("玩家恢复生命值，当前生命值：" + currentHealth);
    }

    public void IncreaseMaxHealth(float amount)
    {
        if (amount <= 0f)
            return;

        maxHealth += amount;
        currentHealth += amount;

        Debug.Log(
            "最大生命值提高：" + amount +
            "，当前生命值：" + currentHealth +
            "/" + maxHealth
        );
    }
    
    void Die()
    {
        Debug.Log("玩家死亡！");

        PlayerMovement movement = GetComponent<PlayerMovement>();
        PlayerFire fire = GetComponent<PlayerFire>();
        PlayerAim aim = GetComponent<PlayerAim>();

        if (movement != null) movement.enabled = false;
        if (fire != null) fire.enabled = false;
        if (aim != null) aim.enabled = false;

        OnPlayerDied?.Invoke();
    }
}
