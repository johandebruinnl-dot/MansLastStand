using UnityEngine;

namespace MLS
{
    /// <summary>The only object in the scene. Everything else is made from here.</summary>
    public class Bootstrap : MonoBehaviour
    {
        void Awake() { DontDestroyOnLoad(gameObject); gameObject.AddComponent<Main>(); }
    }
}
