using UnityEngine;
using UnityEngine.AI;

public class GameFreezeManager : MonoBehaviour
{
    public static GameFreezeManager Instance;

    [Header("Player Movement Scripts")]
    public MonoBehaviour[] playerScriptsToDisable;

    private bool isFrozen = false;

    private void Awake()
    {
        Instance = this;
    }

    public void FreezeGame()
    {
        isFrozen = true;

        foreach (MonoBehaviour script in playerScriptsToDisable)
        {
            if (script != null)
                script.enabled = false;
        }

        EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null)
                enemy.enabled = false;
        }

        NavMeshAgent[] agents = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
        foreach (NavMeshAgent agent in agents)
        {
            if (agent != null)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void UnfreezeGame()
    {
        isFrozen = false;

        foreach (MonoBehaviour script in playerScriptsToDisable)
        {
            if (script != null)
                script.enabled = true;
        }

        EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null)
                enemy.enabled = true;
        }

        NavMeshAgent[] agents = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
        foreach (NavMeshAgent agent in agents)
        {
            if (agent != null)
                agent.isStopped = false;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public bool IsFrozen()
    {
        return isFrozen;
    }
}