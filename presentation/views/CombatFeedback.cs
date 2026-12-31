using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Traduz os eventos da luta em clarão, sangue, faísca, número e tremor. Serve à arena e à demo.</summary>
public sealed class CombatFeedback(GameSettings settings, EffectsView effects, IStainable ground, CameraRig camera, CombatWorld world)
{
    private static readonly Color HitFlash = new(1, 0.95f, 0.85f), HurtFlash = new(1, 0.25f, 0.2f);

    /// <summary>Planta solta seiva, não sangue; o boneco solta palha.</summary>
    private static bool IsPlant(ActorView? view) => view?.Actor is Enemy { Def.Id: "xiquexique" };
    private static bool IsStraw(ActorView? view) => view?.Actor is Enemy { Def.Immortal: true };

    public void React(in SimEvent e, ActorView? view)
    {
        Vector2 at = e.Position.ToGodot(), dir = e.Direction.ToGodot(), lu = world.Player.Position.ToGodot();
        switch (e.Kind)
        {
            case SimEventKind.Swing:
                effects.AddSlash(at, dir, e.Attack!, e.ActorId == 0);
                if (e.Attack!.Id is "dash_heavy" or "boi_marrada" or "heavy" or "boi_pisao" or "ceifa_360" or "chicote_circular" or "investida_pesada")
                {
                    effects.AddRing(at, e.Attack.Range + 8, new Color(0.95f, 0.76f, 0.5f));
                    camera.Kick(0.25f);
                }
                break;
            case SimEventKind.Hit:
                view?.Flash(settings.Flash, HitFlash);
                if (IsStraw(view)) effects.AddDust(at, dir, 6);
                else effects.AddBlood(at, dir, 5 + e.Value / 4, 90 + e.Value * 4, IsPlant(view));
                effects.AddNumber(at, e.Value, e.Value >= 20);
                camera.Kick(e.Attack?.Shake ?? 0.06f);
                break;
            case SimEventKind.Kill:
                effects.AddBlood(at, dir, 18, 210, IsPlant(view));
                if (settings.Blood > 0 && !IsPlant(view)) ground.Stain(at, 6, new Color(0.36f, 0.06f, 0.1f, 0.55f * settings.Blood));
                break;
            case SimEventKind.PlayerHurt or SimEventKind.PlayerDied:
                view?.Flash(settings.Flash, HurtFlash);
                effects.AddBlood(at, dir, 12, 130);
                effects.AddNumber(at, e.Value, true, true);
                camera.Kick(e.Attack?.Shake ?? 0.4f);
                break;
            case SimEventKind.Evaded: effects.AddRing(at, 26, new Color(0.6f, 0.85f, 0.9f)); break;
            case SimEventKind.Blocked:
                effects.AddSpark(at + new Vector2(0, -10), dir);
                effects.AddRing(at, 16, new Color(1, 0.88f, 0.55f));
                break;
            case SimEventKind.GuardBroken:
                effects.AddSpark(at + new Vector2(0, -10), dir);
                effects.AddRing(at, 34, new Color(1, 0.7f, 0.35f));
                camera.Kick(0.35f);
                break;
            case SimEventKind.Reclaimed: effects.AddReclaim(at, e.Value); break;
            case SimEventKind.DevourStarted: effects.AddBlood(at, -dir, IsStraw(view) ? 0 : 10, 60); break;
            case SimEventKind.Devoured:
                effects.AddBlood(at, -dir, 24, 120);
                effects.AddReclaim(lu, e.Value);
                effects.AddRing(lu, 30, new Color(0.9f, 0.15f, 0.2f));
                camera.Kick(0.3f);
                break;
            case SimEventKind.ShotBroken: effects.AddSpark(at + new Vector2(0, -8), dir); break;
            case SimEventKind.Dodge: effects.AddDust(at, -dir, 7); break;
            case SimEventKind.Dash: effects.AddDust(at, -dir, 14); break;
            case SimEventKind.Spawn: effects.AddDust(at, Vector2.Up, 10); break;
            case SimEventKind.WallSlam:
                effects.AddRing(at, 24, new Color(0.95f, 0.8f, 0.6f));
                effects.AddDust(at, dir, 14);
                camera.Kick(0.3f);
                break;

            // Demo v1
            case SimEventKind.Parried or SimEventKind.Reflected:
                effects.AddSpark(at + new Vector2(0, -12), dir);
                effects.AddSpark(at + new Vector2(0, -12), -dir);
                effects.AddRing(at, 36, new Color(0.99f, 0.88f, 0.6f));
                camera.Kick(0.35f);
                break;
            case SimEventKind.Detonated:
                if (IsStraw(view)) effects.AddDust(at, dir, 12);
                else effects.AddBlood(at, dir, 10 + 6 * e.Value, 240, IsPlant(view));
                effects.AddRing(at, 24 + 6 * e.Value, new Color(0.76f, 0.15f, 0.18f));
                break;
            case SimEventKind.WhipPulled: effects.AddWhip(lu, at); break;
            case SimEventKind.FrenzyStarted: effects.AddRing(lu, 60, new Color(0.91f, 0.35f, 0.2f)); camera.Kick(0.4f); break;
            case SimEventKind.ShieldHit: effects.AddRing(at, 24, new Color(0.96f, 0.92f, 0.82f)); break;
            case SimEventKind.ShieldBroken: effects.AddRing(at, 40, new Color(0.96f, 0.92f, 0.82f)); effects.AddDust(at, dir, 16); break;
            case SimEventKind.FireBurst:
                effects.AddSpark(at, Vector2.Up);
                effects.AddRing(at, 50, new Color(0.91f, 0.35f, 0.2f));
                ground.Stain(at, 16, new Color(0.09f, 0.055f, 0.07f, 0.4f));
                camera.Kick(0.45f);
                break;
            case SimEventKind.Bled: effects.AddBlood(at, Vector2.Up, 2, 30); break;
            case SimEventKind.ItemUsed when e.Tag == "cachaca": effects.AddRing(at, 24, new Color(0.99f, 0.88f, 0.6f)); break;
            case SimEventKind.PickedUp: effects.AddSpark(at + new Vector2(0, -6), Vector2.Up); break;
            case SimEventKind.Teleported or SimEventKind.Respawned: effects.AddDust(at, Vector2.Up, 24); break;
        }
    }
}
