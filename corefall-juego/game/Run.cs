using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Engine;

// A run: from the surface until he dies. When he does it is over, with all he had, and what was saved of it goes too: there is only beginning another
public sealed class Run
{
    public int steps, kills, level = 1;
    public Run() { }
    public Run(BinaryReader r) { steps = r.ReadInt32(); kills = r.ReadInt32(); level = r.ReadInt32(); }
    public void Write(BinaryWriter w) { w.Write(steps); w.Write(kills); w.Write(level); }
    public List<string> Told(Player he) { int s = steps / 60; return new List<string> { "Te mató: " + (he.Cause == "" ? "el vacío" : he.Cause), "Nivel " + level + "   ·   Tiempo " + s / 60 + ":" + (s % 60).ToString("00"), "Vencidos " + kills + "   ·   Oro " + he.Gold }; }
}

public partial class App
{
    internal Run run = new Run(); internal int vigor; int fallen;      // vigor: the health at most that he has gained in it
    const int Lies_ = 150;                           // steps he is left lying there before he is told
    internal bool Ended => level != null && player != null && player.Dead;      // nothing of it is saved any more, nor does he get up
    void Over()
    {
        if (!Ended) { fallen = 0; return; } fallen++; if (front == null) return; if (fallen == 1) Unsave(); if (fallen == Lies_) front.Go(Front.Page.Over);
    }
    // there is no going back to it
    internal void Unsave()
    {
        writing?.Wait(); foreach (var file in new[] { Slot, Slot + ".bak" }) try { File.Delete(Path.Combine(Game.Folder, file)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Program.Log("the run that ended is still saved: " + e.Message); }
    }
}
