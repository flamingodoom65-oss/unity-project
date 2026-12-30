using UnityEngine;

public sealed partial class Tenement
{
    sealed class Tenant
    {
        internal Resident who;
        internal Texture2D portrait;
        internal Transform body, sleeve, left, right, carry;
        internal AudioSource sound;
        internal Transform room;
        internal float centre;
        internal BoxCollider bounds;
        internal int lastStep=-1;
    }

    // One figure per resident. Switch sets on the clock, never walk through a locked door.
    // These are short, clear stretches between props, expressed in the building's coordinates.
    void Position(Tenant actor, int watch, float fraction, float phase)
    {
        Resident who = actor.who;
        var routine = BuildingLife.At(who,watch);
        var body = actor.body;
        if (!routine.Visible || (who==Resident.Luca && !parentActor.body.gameObject.activeSelf))
        {
            if (body.gameObject.activeSelf) body.gameObject.SetActive(false);
            return;
        }
        bool child = who == Resident.Luca;
        bool family = child || who == Resident.Elena;
        float x, z, y = 0, yaw = 0, stretch = 0;
        switch (routine.Where)
        {
            case Place.Hall:
                x = 6.95f;
                z = who == Resident.Mara ? -9.1f : who == Resident.Alex ? 17.4f :
                    who == Resident.Iris ? 4 : child ? .1f : 1.65f;
                if (who == Resident.Iris) y = Rise;
                stretch = family ? 2 : 3.2f;
                break;
            case Place.Post:
                x = 4.2f; z = 1.45f; y = -2*Rise; stretch = 2.45f;
                break;
            case Place.Street:
                x = 5.3f; z = -10.35f; y = -2*Rise; stretch = 3.9f;
                break;
            case Place.Shop:
                x = 12.35f; z = child ? 8.3f : 9.85f; y = -2*Rise; yaw = 180; stretch = 1.78f;
                break;
            default:
                y = actor.room.parent.localPosition.y;
                float centre = actor.centre;
                if (who == Resident.Nadia || who == Resident.Iris || who == Resident.Darius)
                {
                    x = 16.08f; z = centre - .89f; stretch = 1.78f;
                }
                else if (child) { x = 14.6f; z = centre - 1.21f; stretch = 1.2f; }
                else if (who == Resident.Elena) { x = 13.41f; z = centre + 1.46f; stretch = .79f; }
                else if (who == Resident.Alex && watch >= 5 && watch < 8)
                { x = 13.94f; z = centre + 2.21f; yaw = 90; }
                else if (who == Resident.Mara && watch < 5)
                { x = 17.05f; z = centre - 1.11f; stretch = 1.04f; }
                else { x = 14.49f; z = centre - .91f; stretch = 1.97f; }
                break;
        }

        // Most of each shift is spent at rest. The two short walks replay after a reload.
        float t = fraction * 2;
        bool returning = t >= 1;
        float u = (returning ? t-1 : t);
        float progress = Mathf.Clamp01((u-.38f)*10);
        bool walking = stretch>0 && progress>0 && progress<1;
        z += stretch * (returning ? 1-progress : progress);
        if (walking) yaw = returning ? -90 : 90;
        var target = new Vector3(x,y,z);
        var rotation = Quaternion.Euler(0,yaw,0);
        if (visitor && Physics.ComputePenetration(actor.bounds, transform.TransformPoint(target),
            transform.rotation * rotation, visitor, visitor.transform.position, visitor.transform.rotation, out _, out _))
        {
            // Wait beside a visitor. Defer a set change if they occupy the arrival spot.
            if (body.gameObject.activeSelf && (body.localPosition-target).sqrMagnitude>4f)
                body.gameObject.SetActive(false);
            return;
        }
        body.localPosition = target;
        body.localRotation = rotation;
        if (!body.gameObject.activeSelf) body.gameObject.SetActive(true);
        int step=(int)(phase*6/3.141593f);
        if(walking && actor.lastStep!=step)
        {
            var foot=routine.Where==Place.Home ? indoorStep : hallStep;
            if(foot) actor.sound.PlayOneShot(foot,child?.052f:.092f);
        }
        actor.lastStep=step;
        float stride = walking ? Mathf.Sin(phase*6)*24 : 0;
        actor.left.localRotation = Quaternion.Euler(0,0,stride);
        actor.right.localRotation = Quaternion.Euler(0,0,-stride);
        float lift = who == Resident.Nadia || child ? 21 : 10;
        actor.sleeve.localRotation = Quaternion.Euler(0,0,-23-lift*Mathf.Sin(phase)-stride);
        bool carrying = child || routine.Where != Place.Home ||
            (who == Resident.Victor && watch < 3) || (who == Resident.Alex && watch == 0);
        if (actor.carry && actor.carry.gameObject.activeSelf != carrying) actor.carry.gameObject.SetActive(carrying);
    }

    Transform Belongings(Transform arm, Resident who)
    {
        var item = new HouseMesh(arm,"Belongings",-.16f,-1.15f,0);
        if (who==Resident.Victor || who==Resident.Nadia || who==Resident.Iris)
        {
            item.Box(0,0,0,.069f,.39f,.53f,HouseMesh.Cream);
            item.Box(-.04f,.05f,0,.017f,.065f,.39f,HouseMesh.Ink);
        }
        else if (who==Resident.Luca)
        {
            item.Box(0,0,0,.27f,.26f,.58f,0x964a33);
            item.Box(0,.19f,.15f,.27f,.16f,.24f,0x49888e);
            for(int i=-1;i<=1;i+=2)item.Box(-.1f,-.15f,i*.18f,.17f,.13f,.13f,HouseMesh.Ink);
        }
        else
        {
            int paint=who==Resident.Alex ? 0x403131 : who==Resident.Mara ? 0x6a483d : 0xae8553;
            item.Box(0,-.32f,0,.3f,.62f,.72f,paint,HouseMesh.Grain);
            item.Box(0,-.04f,0,.21f,.31f,.55f,HouseMesh.Cream);
            item.Box(-.16f,-.21f,0,.04f,.088f,.58f,HouseMesh.Brass);
            if(who==Resident.Mara)for(int i=-1;i<=1;i+=2)item.Box(0,.15f,.17f*i,.06f,.56f,.06f,0x486541);
        }
        Finish(item);
        return item.Node.transform;
    }
}
