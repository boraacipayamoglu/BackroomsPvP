using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The right hand before the eyes of one computer (decision 138). There is one: with a thing it goes down before a hand at a lock or at a wedge
    // comes up, and it waits until that one is down again. A friend who winds at the own arm needs the picture too. It draws the views that have such
    // a hand in their order. A new floor or a new round gets a new one, so no hand of the last round shows.
    public sealed class HandPicture
    {
        private readonly StoneRoomsView rooms;
        private HandMotion hand; private ulong shown = StoneBoard.Nobody;
        public HandMotion Hand => hand;

        public HandPicture(StoneRoomsView rooms) { this.rooms = rooms; }

        // What a computer knows of the round.
        public struct Boards { public StoneBoard Stones; public GateBoard Gates; public GateKeyBoard Keys; public FindBoard Finds; }

        // wants: the thing that this right hand should hold. hands: what the own player does at a gate. gates and finds: null on a floor without them.
        public void Show(GateView gates, FindView finds, in Boards boards, double now, float dt, StoneEyes eyes, bool own, byte wants, (int Gate, GateAction Action, float Seconds) hands,
            Func<ulong, FindInHands> useOf, Func<ulong, Transform> bodyOf, Func<ulong, byte> handOf)
        {
            if (eyes.Client == StoneBoard.Nobody || eyes.Away) wants = HandRules.Empty;
            // What the last survivor's hand did says nothing of the next one's.
            bool works = eyes.Client == shown && gates != null && gates.HandUp || finds != null && finds.HandElsewhere(wants, eyes.Client);
            if (eyes.Client != shown) { shown = eyes.Client; hand.Put(works ? HandRules.Empty : wants); }
            else if (rooms.BareHand && hand.Thing == HandRules.Puzzle) hand.Put(HandRules.Empty);       // the paper is in the fire, and the empty hand comes back
            else if (!(rooms.AtFire && hand.Thing == HandRules.Puzzle && wants != HandRules.Puzzle)) hand.Step(works || rooms.BareHand ? HandRules.Empty : wants, dt);
            eyes.Hand = hand;
            eyes.Wanted = works || wants != HandRules.Empty || hands.Action == GateAction.Unlock || hands.Action == GateAction.WedgeOut || eyes.Client != StoneBoard.Nobody && useOf(eyes.Client).Kind != FindKind.None;
            rooms.Show(boards.Stones, now, dt, eyes, bodyOf, handOf);
            bool down = hand.Way <= 0 && !rooms.BareHand;
            eyes.Down = down && (finds == null || !finds.HandAway);
            if (gates != null) gates.Show(boards.Gates, boards.Keys, dt, eyes, own, hands, bodyOf, boards.Finds);
            eyes.Down = down && (gates == null || !gates.HandUp);
            if (finds != null) finds.Show(boards.Finds, dt, eyes, useOf, bodyOf, hands, handOf);
        }
    }
}
