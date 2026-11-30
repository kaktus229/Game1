using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
public sealed class SelectableUnit : MonoBehaviour
{
    [SerializeField] private NavMeshAgent navMeshAgent;
    [SerializeField] private GameObject selectionIndicator;

    public NavMeshAgent Agent => navMeshAgent;

    private void Awake()
    {
        if (navMeshAgent == null)
        {
            navMeshAgent = GetComponent<NavMeshAgent>();
        }

        if (selectionIndicator == null)
        {
            Transform indicator = transform.Find("SelectionIndicator");
            if (indicator != null)
            {
                selectionIndicator = indicator.gameObject;
            }
        }

        SetSelected(false);
    }

    public void SetSelected(bool isSelected)
    {
        if (selectionIndicator != null && selectionIndicator.activeSelf != isSelected)
        {
            selectionIndicator.SetActive(isSelected);
        }
    }

    public void MoveTo(Vector3 destination)
    {
        if (navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.SetDestination(destination);
        }
    }
}
