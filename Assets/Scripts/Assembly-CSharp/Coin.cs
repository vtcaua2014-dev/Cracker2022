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
	private PickupDefault pickupVisuals;
	private MeshRenderer glowRenderer;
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
		CacheVisualReferences();
	}

	// Keep gameplay colliders and Pickup active: Only Glow is a visual option.
	private void CacheVisualReferences()
	{
		if (pickupVisuals == null) pickupVisuals = GetComponent<PickupDefault>();
		if (pickupVisuals != null && pickupVisuals.glow != null)
		{
			glowRenderer = pickupVisuals.glow.MeshRenderer;
		}
		if (brightnessProperties == null) brightnessProperties = new MaterialPropertyBlock();
	}

	public void ApplyVisualSettings()
	{
		CacheVisualReferences();
		if (pickupVisuals == null) return;

		int brightnessPercent = Mathf.Clamp(PlayerPrefs.GetInt("CUSTOM_COIN_BRIGHTNESS", 100), 50, 150);
		bool onlyGlow = PlayerPrefs.GetInt("CUSTOM_ONLY_COIN_GLOW", 0) != 0;
		float brightness = brightnessPercent / 100f;
		bool pickupVisible = pickupVisuals.IsVisible;
		MeshRenderer coinRenderer = pickupVisuals.meshRenderer;
		if (coinRenderer != null)
		{
			coinRenderer.enabled = pickupVisible && !onlyGlow;
			ApplyBrightness(coinRenderer, brightness);
		}
		if (pickupVisuals.glow != null)
		{
			pickupVisuals.glow.SetVisible(pickupVisible);
			if (glowRenderer != null) ApplyBrightness(glowRenderer, brightness);
		}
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
