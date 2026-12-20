// Ahmed Sajeel - 241976
using UnityEngine;

public enum Marker
{
    Coin = 0,
    Reef = 1,
    Bridge = 2,
    Jump = 3,
    Bomb = 4,
    Log = 5,
    Rock = 6,
    SpeedPad = 7,
    CanyonWall = 8,
    GateRock = 9,
    BuffRock = 10,
    DividerWall = 11,
    EasyArch = 12,
    HardArch = 13,
    HalfLog = 14
}

/// <summary>
/// Trigger component on pooled sea pickups and hazards.
/// </summary>
public class HarborMarker : MonoBehaviour
{
    public Marker kind;
    public HarborGame game;
    public bool isAirborneCoin;
    private bool consumed;
    private bool jumpCleared;

    public void ResetMarkerState()
    {
        consumed = false;
        jumpCleared = false;
        isAirborneCoin = false;
        enabled = (kind == Marker.Coin || kind == Marker.Jump || kind == Marker.Bomb);
    }

    public bool TryMarkJumpCleared()
    {
        if (jumpCleared) return false;
        jumpCleared = true;
        return true;
    }

    private void OnEnable()
    {
        if (kind != Marker.Coin && kind != Marker.Jump && kind != Marker.Bomb) enabled = false;
    }

    private void Update()
    {
        if (kind == Marker.Coin)
        {
            transform.Rotate(0f, 0f, 110f * Time.deltaTime, Space.Self);
        }
        else
        {
            // Spin ONLY the 3D visual child so the floating JUMP/BOMB sign always faces the player cleanly!
            var visual = transform.Find("Visual");
            if (visual != null)
                visual.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
            else
                transform.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (consumed || game == null) return;
        if (other.attachedRigidbody == game.Hull)
        {
            if (kind == Marker.Coin || kind == Marker.Jump || kind == Marker.Bomb || kind == Marker.SpeedPad)
            {
                consumed = true;
            }
            game.Contact(this);
        }
    }
}
