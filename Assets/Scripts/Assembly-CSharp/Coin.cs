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

	// Keep gameplay colliders and Pickup active: Only Glow is a visual option.
	private readonly System.Collections.Generic.Dictionary<Renderer, bool> originalVisibility =
		new System.Collections.Generic.Dictionary<Renderer, bool>();
	private readonly System.Collections.Generic.Dictionary<Glow, bool> originalGlowEnabled =
		new System.Collections.Generic.Dictionary<Glow, bool>();

	public void ApplyVisualSettings()
	{
		int brightnessPercent = Mathf.Clamp(PlayerPrefs.GetInt("CUSTOM_COIN_BRIGHTNESS", 100), 50, 150);
		bool onlyGlow = PlayerPrefs.GetInt("CUSTOM_ONLY_COIN_GLOW", 0) != 0;
		float brightness = brightnessPercent / 100f;

		// Coin meshes are frequently on pivot children, not on the Coin root.
		// Identify glow branches by component/name and hide every other renderer.
		Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer renderer = renderers[i];
			if (renderer == null) continue;
			if (!originalVisibility.ContainsKey(renderer))
				originalVisibility.Add(renderer, renderer.enabled);
			bool glow = IsGlowRenderer(renderer.transform);
			bool wasEnabled = originalVisibility[renderer];
			renderer.enabled = wasEnabled && (!onlyGlow || glow);
			if (renderer is MeshRenderer)
				ApplyBrightness((MeshRenderer)renderer, brightness);
		}

		Glow[] glows = GetComponentsInChildren<Glow>(true);
		for (int i = 0; i < glows.Length; i++)
		{
			Glow glow = glows[i];
			if (glow == null) continue;
			if (!originalGlowEnabled.ContainsKey(glow)) originalGlowEnabled.Add(glow, glow.enabled);
			glow.enabled = onlyGlow || originalGlowEnabled[glow];
		}
	}

	private bool IsGlowRenderer(Transform node)
	{
		while (node != null && node != transform)
		{
			if (node.GetComponent<Glow>() != null ||
				node.name.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
				node.name.IndexOf("halo", StringComparison.OrdinalIgnoreCase) >= 0 ||
				node.name.IndexOf("shine", StringComparison.OrdinalIgnoreCase) >= 0)
				return true;
			node = node.parent;
		}
		return false;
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
