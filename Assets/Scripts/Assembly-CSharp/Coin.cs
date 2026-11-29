using System;
using UnityEngine;

[RequireComponent(typeof(Pickup))]
public class Coin : MonoBehaviour
{
	[HideInInspector]
	public Transform pivot;

	private Vector3 initialPivotPosition;

	private Pickup pickup;

	private void Awake()
	{
		pivot = base.transform.GetChild(0);
		initialPivotPosition = pivot.localPosition;
		pickup = GetComponent<Pickup>();
		Pickup obj = pickup;
		obj.OnPickup = (Pickup.OnPickupDelegate)Delegate.Combine(obj.OnPickup, new Pickup.OnPickupDelegate(OnPickup));
		TrackObject component = GetComponent<TrackObject>();
		component.OnActivate = (TrackObject.OnActivateDelegate)Delegate.Combine(component.OnActivate, new TrackObject.OnActivateDelegate(OnActivate));
		ApplyVisualSettings();
	}

	public void ApplyVisualSettings()
	{
		int brightnessPercent = Mathf.Clamp(PlayerPrefs.GetInt("CUSTOM_COIN_BRIGHTNESS", 100), 50, 150);
		bool onlyGlow = PlayerPrefs.GetInt("CUSTOM_ONLY_COIN_GLOW", 0) != 0;
		float brightness = brightnessPercent / 100f;
		MeshRenderer body = GetComponent<MeshRenderer>();
		if (body != null)
		{
			body.enabled = !onlyGlow;
			ApplyBrightness(body, brightness);
		}

		Transform glowTransform = base.transform.Find("pivot/Glow");
		if (glowTransform != null)
		{
			Glow glow = glowTransform.GetComponent<Glow>();
			if (glow != null) glow.enabled = brightnessPercent > 0;
			MeshRenderer glowRenderer = glowTransform.GetComponentInChildren<MeshRenderer>(true);
			if (glowRenderer != null)
			{
				glowRenderer.enabled = brightnessPercent > 0;
				ApplyBrightness(glowRenderer, brightness);
			}
		}
	}

	private static void ApplyBrightness(MeshRenderer renderer, float brightness)
	{
		Material material = renderer.sharedMaterial;
		if (material == null) return;
		MaterialPropertyBlock block = new MaterialPropertyBlock();
		renderer.GetPropertyBlock(block);
		if (material.HasProperty("_Color"))
		{
			Color color = material.GetColor("_Color");
			color.r *= brightness;
			color.g *= brightness;
			color.b *= brightness;
			block.SetColor("_Color", color);
		}
		if (material.HasProperty("_TintColor"))
		{
			Color color = material.GetColor("_TintColor");
			color.r *= brightness;
			color.g *= brightness;
			color.b *= brightness;
			block.SetColor("_TintColor", color);
		}
		if (material.HasProperty("_MainColor"))
		{
			Color color = material.GetColor("_MainColor");
			color.r *= brightness;
			color.g *= brightness;
			color.b *= brightness;
			block.SetColor("_MainColor", color);
		}
		if (material.HasProperty("_EmissionColor"))
		{
			Color color = material.GetColor("_EmissionColor");
			color.r *= brightness;
			color.g *= brightness;
			color.b *= brightness;
			block.SetColor("_EmissionColor", color);
		}
		renderer.SetPropertyBlock(block);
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
