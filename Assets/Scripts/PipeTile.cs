using UnityEngine;

public enum TileKind { Empty, Straight, Corner, Tee, Cross, Kettle, Cup }

// One tile on the board. Stores its type and rotation, and animates turning.
public class PipeTile : MonoBehaviour {
    // Direction bits for pipe openings
    public const int N = 1, E = 2, S = 4, W = 8;

    public TileKind kind;
    public bool locked;
    public int rotation;      // 0-3, clockwise quarter turns
    public int x, y;          // Grid position (row 0 is the top)
    public bool filled;

    private SpriteRenderer pipeRenderer;
    private Transform pipeTransform;
    private float visualAngle;
    private float targetAngle;
    private float pop = 0f;   // Bounce animation when a cup fills

    // Openings of each piece before it is rotated
    public static int BaseMask(TileKind k) {
        switch (k) {
            case TileKind.Straight: return N | S;
            case TileKind.Corner: return N | E;
            case TileKind.Tee: return N | E | S;
            case TileKind.Cross: return N | E | S | W;
            case TileKind.Kettle: return E;
            case TileKind.Cup: return W;
            default: return 0;
        }
    }

    // Rotates a set of openings clockwise by the given number of quarter turns
    public static int RotateMask(int mask, int turns) {
        turns = ((turns % 4) + 4) % 4;
        for (int i = 0; i < turns; i++) {
            mask = ((mask << 1) | (mask >> 3)) & 15;
        }
        return mask;
    }

    public int Openings {
        get { return RotateMask(BaseMask(kind), rotation); }
    }

    public bool CanRotate {
        get { return !locked && (kind == TileKind.Straight || kind == TileKind.Corner || kind == TileKind.Tee); }
    }

    public void Setup(TileKind k, bool isLocked, int rot, int gx, int gy) {
        kind = k;
        locked = isLocked;
        x = gx;
        y = gy;

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(transform, false);
        SpriteRenderer bgRenderer = bg.AddComponent<SpriteRenderer>();
        bgRenderer.sprite = TileArt.Background(locked);
        bgRenderer.sortingOrder = 0;

        GameObject pipe = new GameObject("Pipe");
        pipe.transform.SetParent(transform, false);
        pipeTransform = pipe.transform;
        pipeRenderer = pipe.AddComponent<SpriteRenderer>();
        pipeRenderer.sortingOrder = 1;

        filled = (kind == TileKind.Kettle);
        RefreshSprite();
        SetRotation(rot, true);
    }

    // Sets the rotation directly (used when loading, scrambling, and resetting)
    public void SetRotation(int rot, bool instant) {
        rotation = ((rot % 4) + 4) % 4;
        targetAngle = rotation * 90f;
        if (instant) {
            visualAngle = targetAngle;
            ApplyVisual();
        }
    }

    // Turns one quarter: dir = 1 clockwise, -1 counter-clockwise (animated)
    public void Turn(int dir) {
        rotation = ((rotation + dir) % 4 + 4) % 4;
        targetAngle += 90f * dir;
    }

    public void SetFilled(bool f) {
        if (kind == TileKind.Kettle) f = true;
        if (f == filled) return;
        filled = f;
        RefreshSprite();
        if (f && kind == TileKind.Cup) pop = 1f;
    }

    void RefreshSprite() {
        pipeRenderer.sprite = TileArt.Pipe(kind, filled);
    }

    void Update() {
        visualAngle = Mathf.MoveTowards(visualAngle, targetAngle, 900f * Time.deltaTime);
        if (pop > 0f) {
            pop = Mathf.Max(0f, pop - Time.deltaTime * 3f);
        }
        ApplyVisual();
    }

    void ApplyVisual() {
        pipeTransform.localRotation = Quaternion.Euler(0, 0, -visualAngle);
        float s = 1f + 0.18f * Mathf.Sin(pop * Mathf.PI);
        pipeTransform.localScale = new Vector3(s, s, 1f);
    }
}
