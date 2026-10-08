namespace HoldItTogether;

internal static partial class RotHooks
{
    private static void On_Player_Die(On.Player.orig_Die orig, Player self)
    {
        SystemState? system = null;

        if (!self.dead && RotModule.Of(self) is { CanTransform: true })
        {
            system = SystemState.Of(self.abstractCreature.world.game);
        }

        system?.StartTransforming();

        orig(self);

        if (!self.dead)
        {
            system?.StopTransforming();
        }
    }

    private static void On_RainWorldGame_GameOver(On.RainWorldGame.orig_GameOver orig, RainWorldGame self, Creature.Grasp dependentOnGrasp)
    {
        if (SystemState.Of(self) is not { IsTransforming: true })
        {
            orig(self, dependentOnGrasp);
        }
    }

    private static void On_RainWorldGame_Update(On.RainWorldGame.orig_Update orig, RainWorldGame self)
    {
        orig(self);

        if (self.GamePaused || !self.processActive || SystemState.Of(self) is not { IsTransforming: true } system)
        {
            return;
        }

        if (self.Players[0].realizedCreature is Player body && RotModule.Of(body) is { CanMend: true } module)
        {
            module.UpdateTransforming();
        }
        else
        {
            system.StopTransforming();
            self.GameOver(null);
        }
    }

    private static CreatureTemplate.Relationship On_CreatureTemplate_CreatureRelationship(On.CreatureTemplate.orig_CreatureRelationship_CreatureTemplate orig, CreatureTemplate self, CreatureTemplate crit) => orig(self, RotModule.IsTransformedTemplate(crit) ? StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.DaddyLongLegs) : crit);

    private static void On_RelationshipTracker_SortCreatureIntoModule(On.RelationshipTracker.orig_SortCreatureIntoModule orig, RelationshipTracker self, RelationshipTracker.DynamicRelationship relCrit, CreatureTemplate.Relationship newRelationship) => orig(self, relCrit, RelationshipOf(self.AI, relCrit.trackerRep.representedCreature) ?? newRelationship);

    private static void On_DynamicRelationship_Update(On.RelationshipTracker.DynamicRelationship.orig_Update orig, RelationshipTracker.DynamicRelationship self)
    {
        orig(self);

        if (RelationshipOf(self.rt.AI, self.trackerRep.representedCreature) is not { } relationship)
        {
            return;
        }

        if (relationship.type != self.currentRelationship.type)
        {
            self.rt.SortCreatureIntoModule(self, relationship);
        }

        self.trackerRep.priority = relationship.intensity * self.trackedByModuleWeigth;
        self.currentRelationship = relationship;
    }

    private static float On_LocustSystem_SwarmScore(On.LocustSystem.orig_SwarmScore_CreatureTemplate_bool orig, LocustSystem self, CreatureTemplate template, bool dead) => orig(self, RotModule.IsTransformedTemplate(template) ? StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.DaddyLongLegs) : template, dead);

    private static bool On_LocustSystem_CanKill(On.LocustSystem.orig_CanKill orig, LocustSystem self, Creature creature) => !RotModule.IsTransformedTemplate(creature.Template) && orig(self, creature);

    private static CreatureTemplate.Relationship? RelationshipOf(ArtificialIntelligence ai, AbstractCreature target) => RotModule.IsTransformedTemplate(target.creatureTemplate) ? ai.StaticRelationship(target) : null;
}
