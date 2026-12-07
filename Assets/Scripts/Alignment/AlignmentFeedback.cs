using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AlignmentFeedback : MonoBehaviour
{
    [SerializeField] private AlignmentManager alignmentManager;
    [Tooltip("Everything under this transform is hidden until the first alignment.")]
    [SerializeField] private Transform sharedSpace;
    [Tooltip("A world-space text object saying ALIGNED. Leave it active; this script hides it.")]
    [SerializeField] private GameObject alignedBanner;
    [SerializeField] private float bannerSeconds = 2.5f;

    private readonly List<Renderer> hidden = new List<Renderer>();

    private void OnEnable()
    {
        if (alignmentManager != null) alignmentManager.OnAligned += HandleAligned;
    }

    private void OnDisable()
    {
        if (alignmentManager != null) alignmentManager.OnAligned -= HandleAligned;
    }

    private void Start()
    {
        if (alignedBanner != null) alignedBanner.SetActive(false);

        if (alignmentManager != null && !alignmentManager.IsAligned && sharedSpace != null)
        {
            foreach (var r in sharedSpace.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                r.enabled = false;
                hidden.Add(r);
            }
        }
    }

    private void HandleAligned()
    {
        foreach (var r in hidden) if (r != null) r.enabled = true;
        hidden.Clear();

        if (alignedBanner != null)
        {
            StopAllCoroutines();
            StartCoroutine(ShowBanner());
        }
    }

    private IEnumerator ShowBanner()
    {
        alignedBanner.SetActive(true);
        yield return new WaitForSeconds(bannerSeconds);
        alignedBanner.SetActive(false);
    }
}
