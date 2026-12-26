using System.Numerics;

namespace Encourado.Core;

public enum ActionKind { None, Light, Heavy, Dodge, Dash, Devour }

/// <summary>Intenção do jogador em um tick, já sem qualquer noção de dispositivo.</summary>
public readonly record struct InputFrame(Vector2 Move, Vector2 Aim, ActionKind Pressed)
{
    public static readonly InputFrame Empty = new(Vector2.Zero, Vector2.Zero, ActionKind.None);
}

/// <summary>Guarda o último botão por alguns ticks para que apertos antecipados não se percam.</summary>
public sealed class InputBuffer(int window)
{
    private int _age;

    public ActionKind Pending { get; private set; }

    public void Push(ActionKind action)
    {
        if (action == ActionKind.None) return;
        Pending = action;
        _age = 0;
    }

    public void Tick()
    {
        if (Pending != ActionKind.None && ++_age > window) Clear();
    }

    public void Clear() => Pending = ActionKind.None;
}
