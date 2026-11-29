using System;
using UnityEngine;

[RequireComponent(typeof(Pickup))]
public class Coin : MonoBehaviour
{
	private static readonly int ColorProperty = Shader.PropertyToID("_Color");
	private static readonly int TintColorProperty = Shader.PropertyToID("_TintColor");
	private static readonly int MainColorProperty = Shader.PropertyToID("_MainColor");
	private static readonly int EmissionColorProperty = Shader.PropertyToID("_EmissionColor");

	[HideInInspector]
	public Transform pivot;

	private Vector3 initialPivotPosition;

	private Pickup pickup;
	private Renderer[] visualRenderers;
	private bool[] originalRendererVisibility;
	private bool[] glowRendererFlags;
	private Glow[] glowComponents;
	private bool[] originalGlowEnabled;
	private MaterialPropertyBlock brightnessProperties;

	private void Awake()
	{
		pivot = base.transform.GetChild(0);
		initialPivotPosition = pivot.localPosition;
		pickup = GetComponent<Pickup>();
		Pickup obj = pickup;
		obj.OnPickup = (Pickup.OnPickupDelegate)Delegate.Combine(obj.OnPickup, new Pickup.OnPickupDelegate(OnPickup));
		TrackObject component = GetComponent<TrackObject>();
		component.OnActivate = (TrackObject.OnActivateDelegate)Delegate.Combine(component.OnActivate, new TrackObject.OnActivateDelegate(OnActivate));
		CacheVisualComponents();
		ApplyVisualSettings();
	}

	// Keep gameplay colliders and Pickup active: Only Glow is a visual option.
	private void CacheVisualComponents()
	{
		visualRenderers = GetComponentsInChildren<Renderer>(true);
		originalRendererVisibility = new bool[visualRenderers.Length];
		glowRendererFlags = new bool[visualRenderers.Length];
		for (int i = 0; i < visualRenderers.Length; i++)
		{
			Renderer renderer = visualRenderers[i];
			originalRendererVisibility[i] = renderer != null && renderer.enabled;
			glowRendererFlags[i] = renderer != null && IsGlowRenderer(renderer.transform);
		}

		glowComponents = GetComponentsInChildren<Glow>(true);
		originalGlowEnabled = new bool[glowComponents.Length];
		for (int i = 0; i < glowComponents.Length; i++)
			originalGlowEnabled[i] = glowComponents[i] != null && glowComponents[i].enabled;

		brightnessProperties = new MaterialPropertyBlock();
	}

	public void ApplyVisualSettings()
	{
		int brightnessPercent = Mathf.Clamp(PlayerPrefs.GetInt("CUSTOM_COIN_BRIGHTNESS", 100), 50, 150);
		bool onlyGlow = PlayerPrefs.GetInt("CUSTOM_ONLY_COIN_GLOW", 0) != 0;
		float brightness = brightnessPercent / 100f;

		// Coin meshes are frequently on pivot children, not on the Coin root.
		// Identify glow branches by component/name and hide every other renderer.
		for (int i = 0; i < visualRenderers.Length; i++)
		{
			Renderer renderer = visualRenderers[i];
			if (renderer == null) continue;
			renderer.enabled = originalRendererVisibility[i] && (!onlyGlow || glowRendererFlags[i]);
			if (renderer is MeshRenderer)
				ApplyBrightness((MeshRenderer)renderer, brightness);
		}

		for (int i = 0; i < glowComponents.Length; i++)
		{
			Glow glow = glowComponents[i];
			if (glow == null) continue;
			glow.enabled = onlyGlow || originalGlowEnabled[i];
		}
	}

	private bool IsGlowRenderer(Transform node)
	{
		while (node != null)
		{
			if (node.GetComponent<Glow>() != null ||
				node.name.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
				node.name.IndexOf("halo", StringComparison.OrdinalIgnoreCase) >= 0 ||
				node.name.IndexOf("shine", StringComparison.OrdinalIgnoreCase) >= 0)
				return true;
			if (node == transform) break;
			node = node.parent;
		}
		return false;
	}

	private void ApplyBrightness(MeshRenderer renderer, float brightness)
	{
		Material material = renderer.sharedMaterial;
		if (material == null) return;
		brightnessProperties.Clear();
		renderer.GetPropertyBlock(brightnessProperties);
		if (material.HasProperty(ColorProperty))
		{
			Color color = material.GetColor(ColorProperty);
			color.r *= brightness;
			color.g *= brightness;
			color.b *= brightness;
			brightnessProperties.SetColor(ColorProperty, color);
		}
		if (material.HasProperty(TintColorProperty))
		{
			Color color = material.GetColor(TintColorProperty);
			color.r *= brightness;
			color.g *= brightness;
			color.b *= brightness;
			brightnessProperties.SetColor(TintColorProperty, color);
		}
		if (material.HasProperty(MainColorProperty))
		{
			Color color = material.GetColor(MainColorProperty);
			color.r *= brightness;
			color.g *= brightness;
			color.b *= brightness;
			brightnessProperties.SetColor(MainColorProperty, color);
		}
		if (material.HasProperty(EmissionColorProperty))
		{
			Color color = material.GetColor(EmissionColorProperty);
			color.r *= brightness;
			color.g *= brightness;
			color.b *= brightness;
			brightnessProperties.SetColor(EmissionColorProperty, color);
		}
		renderer.SetPropertyBlock(brightnessProperties);
	}

	private void OnPickup(CharacterPickupParticles pickupParticles)
	{
		if (PlayerInfo.Instance.hasDoubleCoins)
		{
			GameStats.Instance.coins += 2;
		}
		else
		{
			GameStats.Instance.coins++;
		}
		pickupParticles.PickedUpCoin(pickup);
	}

	private void OnActivate()
	{
		pivot.localPosition = initialPivotPosition;
		ApplyVisualSettings();
	}
}
