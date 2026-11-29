// One customer order: who is asking, what they say, and the pipe layout.
//
// Each row is a list of cells separated by spaces. A cell is a letter plus a rotation digit (0-3).
//   K = kettle (the tea source)          C = cup (must be filled)
//   i = straight pipe   l = corner pipe   t = tee pipe   x = cross pipe
//   Uppercase I, L, T = locked pipe (can't be turned)
//   .. = empty space
// Layouts are written in their SOLVED state. The game scrambles the pipes
// that can turn when the level loads, so every level is guaranteed solvable.
public class LevelInfo {
    public string customer;
    public string order;
    public string thanks;
    public string[] rows;

    public LevelInfo(string customer, string order, string thanks, params string[] rows) {
        this.customer = customer;
        this.order = order;
        this.thanks = thanks;
        this.rows = rows;
    }
}

public static class LevelData {
    public static readonly LevelInfo[] Levels = {
        new LevelInfo(
            "Mabel, the mail carrier",
            "Just a plain black tea, dear. I'm soaked to the bone!",
            "Ahh, that hits the spot. Your grandmother would be proud.",
            "K0 i1 i1 C0"),

        new LevelInfo(
            "Pip, the baker's apprentice",
            "Could I get something warm? The ovens broke again.",
            "Warm hands make happy bread. Thank you!",
            "K0 l2 ..",
            ".. l0 C0"),

        new LevelInfo(
            "Rowan and Wren, the twins",
            "Two cups, please! And they have to be exactly the same!",
            "Identical! You're the best!",
            ".. l1 C0",
            "K0 t2 ..",
            ".. l0 C0"),

        new LevelInfo(
            "Captain Elm, the old lighthouse keeper",
            "Your grandmother's pipes are stubborn. Some of them won't budge at all.",
            "Just like she used to make it. Welcome home, kiddo.",
            "K1 .. l1 l2",
            "l0 I1 l3 i0",
            ".. .. .. C1"),

        new LevelInfo(
            "Mayor Thistle",
            "Tea for me and my assistant. Quickly, but carefully!",
            "The town is lucky to have this shop open again.",
            "l2 .. l1 C0",
            "K0 t1 l3 i0",
            ".. I0 l1 ..",
            "i0 l0 i1 C0"),

        new LevelInfo(
            "Hazel and Moss, the lantern makers",
            "Your grandmother always made our tea on festival nights. Could you?",
            "The lanterns will be ready in time. She'd be so proud of you.",
            "K1 l3 .. l1 C0",
            "i0 l1 I1 l3 i1",
            "l0 t3 l2 t0 l2",
            "l1 i1 l0 i1 C0"),
    };
}
