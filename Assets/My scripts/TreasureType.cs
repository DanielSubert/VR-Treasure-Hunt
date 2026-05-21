using UnityEngine;

public enum TreasureKind
{
    Tutorial,
    Game
}

public class TreasureType : MonoBehaviour
{
    public TreasureKind kind = TreasureKind.Game;
}
