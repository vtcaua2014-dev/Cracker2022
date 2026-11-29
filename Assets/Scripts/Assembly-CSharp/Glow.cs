using UnityEngine;

public class Glow : MonoBehaviour
{
	private MeshRenderer meshRenderer;

	public void Awake()
	{
		CacheRenderer();
	}

	public void SetVisible(bool visible)
	{
		// PickupDefault can call this before this component's Awake runs.
		CacheRenderer();
		if (meshRenderer != null)
		{
			meshRenderer.enabled = visible;
		}
		base.enabled = visible;
	}

	public MeshRenderer MeshRenderer
	{
		get
		{
			CacheRenderer();
			return meshRenderer;
		}
	}

	private void CacheRenderer()
	{
		if (meshRenderer == null)
			meshRenderer = GetComponentInChildren<MeshRenderer>(true);
	}
}
