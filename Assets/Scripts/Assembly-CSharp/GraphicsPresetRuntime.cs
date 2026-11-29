using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Applies quality to actual scene renderers and particle systems, not just the menu label.
// Persisted across scene loads so newly instantiated track segments also receive settings.
public sealed class GraphicsPresetRuntime : MonoBehaviour
{
	private static readonly Dictionary<Renderer, ShadowCastingMode> originalShadows = new Dictionary<Renderer, ShadowCastingMode>();
	private static readonly Dictionary<Renderer, bool> originalReceive = new Dictionary<Renderer, bool>();
	private static readonly Dictionary<ParticleSystem, float> originalParticleRates = new Dictionary<ParticleSystem, float>();
	private float nextRefresh;
	private int appliedQuality = -1;

	private void OnEnable()
	{
		UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
	{
		CustomGameSettings.ReapplyGraphicsToScene();
	}

	private void Update()
	{
		if (Time.unscaledTime < nextRefresh && appliedQuality == CustomGameSettings.GraphicsLevel) return;
		nextRefresh = Time.unscaledTime + 2f;
		appliedQuality = CustomGameSettings.GraphicsLevel;
		CustomGameSettings.ReapplyGraphicsToScene();
	}

	public static void ApplySceneObjects(int quality)
	{
		Renderer[] renderers = Object.FindObjectsOfType<Renderer>();
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer r = renderers[i];
			if (r == null || r.GetComponentInParent<UIWidget>() != null) continue;
			if (!originalShadows.ContainsKey(r))
			{
				originalShadows[r] = r.shadowCastingMode;
				originalReceive[r] = r.receiveShadows;
			}
			r.shadowCastingMode = quality >= 2 ? ShadowCastingMode.Off : originalShadows[r];
			r.receiveShadows = quality <= 1 && originalReceive[r];
		}

		ParticleSystem[] particles = Object.FindObjectsOfType<ParticleSystem>();
		for (int i = 0; i < particles.Length; i++)
		{
			ParticleSystem ps = particles[i];
			if (ps == null || ps.GetComponentInParent<UIWidget>() != null) continue;
			var emission = ps.emission;
			if (!originalParticleRates.ContainsKey(ps))
				originalParticleRates[ps] = emission.rateOverTimeMultiplier;
			emission.rateOverTimeMultiplier = originalParticleRates[ps] *
				(quality == 0 ? 1.25f : quality == 1 ? 1f : quality == 2 ? 0.45f : 0.1f);
		}
	}
}
