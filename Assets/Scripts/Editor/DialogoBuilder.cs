using System.IO;
using UnityEngine;
using UnityEditor;

// ─────────────────────────────────────────────────────────────────────────────
//  DialogoBuilder  (Editor-only)
//  ─────────────────────────────
//  Generates every character conversation (from the design doc) as DialogoData
//  assets with branching choices, assigns each its big portrait + voice, wires
//  the three conversations onto each talker prefab, and hands the dialogue manager
//  the choice-button sprite + player voice.
//
//  Run from:  MilesMugs ▸ Build Conversations
// ─────────────────────────────────────────────────────────────────────────────

public static class DialogoBuilder
{
    const string Dir = "Assets/Conversas";

    [MenuItem("MilesMugs/Build Conversations")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets", "Conversas");

        Sprite pArnold = Spr("dialogo_arnold"), pRoberto = Spr("dialogo_camionista"),
               pCherrie = Spr("dialogo_florista"), pAlien = Spr("dialogo_alien");
        AudioClip vArnold = Wav("arlindo30"), vRoberto = Wav("camionista30"),
                  vCherrie = Wav("florista30"), vAlien = Wav("alien30");

        var arnold = new[] {
            Criar("Arnold", "Arnold_1", pArnold, vArnold, Arnold1()),
            Criar("Arnold", "Arnold_2", pArnold, vArnold, Arnold2()),
            Criar("Arnold", "Arnold_3", pArnold, vArnold, Arnold3()),
        };
        var roberto = new[] {
            Criar("Roberto", "Roberto_1", pRoberto, vRoberto, Roberto1()),
            Criar("Roberto", "Roberto_2", pRoberto, vRoberto, Roberto2()),
            Criar("Roberto", "Roberto_3", pRoberto, vRoberto, Roberto3()),
        };
        var cherrie = new[] {
            Criar("Cherrie", "Cherrie_1", pCherrie, vCherrie, Cherrie1()),
            Criar("Cherrie", "Cherrie_2", pCherrie, vCherrie, Cherrie2()),
            Criar("Cherrie", "Cherrie_3", pCherrie, vCherrie, Cherrie3()),
        };
        var alien = new[] {
            Criar("Alien", "Alien_1", pAlien, vAlien, Alien1()),
            Criar("Alien", "Alien_2", pAlien, vAlien, Alien2()),
            Criar("Alien", "Alien_3", pAlien, vAlien, Alien3()),
        };

        var rel = new System.Collections.Generic.List<string>();
        rel.Add(Wire("Arnold",  arnold)  ? "  • Arnold ← 3"  : "  • Arnold: no NPCFalante prefab");
        rel.Add(Wire("Roberto", roberto) ? "  • Roberto ← 3" : "  • Roberto: no NPCFalante prefab");
        rel.Add(Wire("Cherrie", cherrie) ? "  • Cherrie ← 3" : "  • Cherrie: no NPCFalante prefab");
        rel.Add(Wire("Alien",   alien)   ? "  • Alien ← 3"   : "  • Alien: no NPCFalante prefab");

        var dlg = Object.FindObjectOfType<Gestor_Dialogo>(true);
        if (dlg != null)
        {
            dlg.spriteOpcao = Spr("opcao1");
            if (dlg.vozJogador == null) dlg.vozJogador = Wav("millie30");
            EditorUtility.SetDirty(dlg);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("<color=green>[DialogoBuilder]</color> Built 12 conversations (4 characters × 3) with choices, " +
                  "assigned portraits + voices, wired to prefabs:\n" + string.Join("\n", rel) +
                  (dlg != null ? "\nDialogue manager: option sprite + player voice set." : "\nGestor_Dialogo NOT found."));
    }

    // ── Builders ─────────────────────────────────────────────────────────────
    static LinhaDialogo M(string t) => new LinhaDialogo { falante = Falante.Esquerda, texto = t };
    static LinhaDialogo N(string t) => new LinhaDialogo { falante = Falante.Direita,  texto = t };
    static LinhaDialogo Esc(params Opcao[] ops) => new LinhaDialogo { opcoes = ops };
    static Opcao Op(string label, params LinhaDialogo[] r)
    {
        var rr = new LinhaResp[r.Length];
        for (int i = 0; i < r.Length; i++)
            rr[i] = new LinhaResp { falante = r[i].falante, texto = r[i].texto, expressao = r[i].expressao };
        return new Opcao { textoOpcao = label, resposta = rr };
    }

    static DialogoData Criar(string nome, string ficheiro, Sprite retrato, AudioClip voz, LinhaDialogo[] linhas)
    {
        string path = $"{Dir}/{ficheiro}.asset";
        var d = AssetDatabase.LoadAssetAtPath<DialogoData>(path);
        bool novo = d == null;
        if (novo) d = ScriptableObject.CreateInstance<DialogoData>();
        d.nomePersonagem = nome; d.retrato = retrato; d.voz = voz; d.linhas = linhas; d.repetivel = true;
        if (novo) AssetDatabase.CreateAsset(d, path); else EditorUtility.SetDirty(d);
        return d;
    }

    static Sprite Spr(string nome)
    {
        foreach (var g in AssetDatabase.FindAssets(nome + " t:Sprite"))
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)))
                if (o is Sprite s) return s;
        return null;
    }

    static AudioClip Wav(string nome)
    {
        foreach (var g in AssetDatabase.FindAssets(nome + " t:AudioClip"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == nome) return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        }
        return null;
    }

    static bool Wire(string prefab, DialogoData[] convs)
    {
        foreach (var g in AssetDatabase.FindAssets($"{prefab} t:Prefab"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) != prefab) continue;
            var root = PrefabUtility.LoadPrefabContents(p);
            var f = root.GetComponent<NPCFalante>() ?? root.GetComponentInChildren<NPCFalante>(true);
            bool ok = f != null;
            if (ok) f.conversas = convs;
            PrefabUtility.SaveAsPrefabAsset(root, p);
            PrefabUtility.UnloadPrefabContents(root);
            return ok;
        }
        return false;
    }

    // ── ARNOLD ───────────────────────────────────────────────────────────────
    static LinhaDialogo[] Arnold1() => new[] {
        N("So. You're the niece."),
        M("That sounds like you've already judged me."),
        N("I'm still deciding."),
        M("Generous."),
        N("Your uncles ran this place for years. People knew them."),
        M("I know. That's part of why I came."),
        N("From the city, right?"),
        M("Yes."),
        N("Hm. City people usually miss noise when it gets too quiet here."),
        M("I thought I would. But the quiet feels... different."),
        N("Different good or different scary?"),
        Esc(
            Op("A bit of both.",
               M("A bit of both."), N("Sensible answer. Annoying, but sensible.")),
            Op("Mostly scary, honestly.",
               M("Mostly scary, honestly."), N("Good. Means you're paying attention."))),
        M("Did you know my uncles well?"),
        N("Well enough to know they'd laugh seeing you try to act brave."),
        M("That obvious?"),
        N("Painfully."),
    };

    static LinhaDialogo[] Arnold2() => new[] {
        N("You changed the place."),
        M("Is that a crime?"),
        N("Depends on the curtains."),
        M("The old ones were falling apart."),
        N("They had character."),
        M("They had dust."),
        N("Same thing, after a certain age."),
        M("I'm trying to make it feel alive again. Not erase what it was."),
        N("Hm."),
        M("That \"hm\" had layers."),
        N("This place used to be loud. People talking, chairs scraping, your uncles arguing in the kitchen."),
        M("Sounds chaotic."),
        N("It was. But good chaotic."),
        Esc(
            Op("I want that back.",
               M("I want that back."), N("Then don't force it. Let people return slowly.")),
            Op("I'm still figuring out what this place should become.",
               M("I'm still figuring out what this place should become."), N("Better than pretending you already know."))),
        M("You give advice like you're allergic to kindness."),
        N("Kindness makes people expect smiles."),
        M("Tragic."),
    };

    static LinhaDialogo[] Arnold3() => new[] {
        N("You're still here."),
        M("Good morning to you too."),
        N("Thought the countryside might scare you off."),
        M("It tried."),
        N("The silence?"),
        M("The silence. The slow mornings. Knowing everyone notices everything."),
        N("That's village life. Privacy died here before I was born."),
        M("In the city, nobody cared what I did."),
        N("And you liked that?"),
        M("I thought I did."),
        N("Hm."),
        M("There it is again."),
        N("Maybe being noticed isn't always bad."),
        Esc(
            Op("I think I'm starting to like it.",
               M("I think I'm starting to like it."), N("Careful. That's how places keep you.")),
            Op("It still feels strange.",
               M("It still feels strange."), N("Most good things do at first."))),
        M("Was that almost comforting?"),
        N("No."),
        M("It was."),
        N("Don't ruin it."),
    };

    // ── ROBERTO ──────────────────────────────────────────────────────────────
    static LinhaDialogo[] Roberto1() => new[] {
        N("Buenas tardes. Is this place open?"),
        M("It is."),
        N("Excellent. The sign looked friendly, so I trusted it."),
        M("Risky strategy."),
        N("I live dangerously. I drive a truck through roundabouts."),
        M("First time here?"),
        N("First time stopping. I'm Roberto."),
        M("Roberto."),
        N("Róbertó."),
        M("Róbertó?"),
        N("Better. The name needs rhythm."),
        M("I'll practice."),
        N("And you are the new owner?"),
        M("Millie. Former city person, current countryside experiment."),
        N("Ah. So we are both travelers."),
        M("You on purpose. Me emotionally."),
        Esc(
            Op("I'm still getting used to it.",
               M("I'm still getting used to it."), N("The countryside is patient. People are less patient, but the fields are kind.")),
            Op("I needed a change.",
               M("I needed a change."), N("Big changes are like bad roads. You complain, but they still take you somewhere."))),
        M("That was unexpectedly wise."),
        N("I have many talents. Most are useless at toll booths."),
    };

    static LinhaDialogo[] Roberto2() => new[] {
        N("Róbertó has returned."),
        M("Referring to yourself in third person now?"),
        N("Only when the entrance deserves drama."),
        M("Naturally."),
        N("I passed three villages today. In one, a goat blocked the road like it owned property."),
        M("Maybe it did."),
        N("That goat had authority. I respected it."),
        M("Country life has been full of surprises."),
        N("You miss the city?"),
        M("Sometimes. Mostly the convenience."),
        N("Ah, yes. The sacred city ritual of having five shops open at midnight for no good reason."),
        M("Exactly."),
        Esc(
            Op("But here people actually talk to each other.",
               M("But here people actually talk to each other."), N("Dangerous. Soon they will know your favorite weather.")),
            Op("Here everything takes longer.",
               M("Here everything takes longer."), N("That can be good. Fast lives make tired hearts."))),
        M("You sound like you've been on the road too long."),
        N("Absolutely. My truck knows my secrets."),
        M("Should I be concerned?"),
        N("Only if it starts talking back."),
    };

    static LinhaDialogo[] Roberto3() => new[] {
        N("Millie, I have news."),
        M("Good news or Roberto news?"),
        N("Those are the same thing, usually."),
        M("Bold claim."),
        N("I found a dog in my truck."),
        M("Found?"),
        N("I left for five minutes. Came back. Dog in the passenger seat. Judging me."),
        M("What did you do?"),
        N("Negotiated."),
        M("With the dog?"),
        N("He had strong eyes."),
        M("Obviously."),
        N("Road life is lonely. Maybe he noticed."),
        Esc(
            Op("Maybe he chose you.",
               M("Maybe he chose you."), N("That is beautiful and inconvenient.")),
            Op("Maybe he just liked your truck.",
               M("Maybe he just liked your truck."), N("Understandable. It has character."))),
        M("Are you keeping him?"),
        N("If nobody claims him."),
        M("Name?"),
        N("Don Pancho."),
        M("You already named him."),
        N("Emotionally, yes."),
    };

    // ── CHERRIE ──────────────────────────────────────────────────────────────
    static LinhaDialogo[] Cherrie1() => new[] {
        N("Hi. You're Millie, right?"),
        M("I am. Should I be worried?"),
        N("No. Small towns just learn names quickly."),
        M("That is both sweet and terrifying."),
        N("I'm Cherrie. I run the flower shop across the road."),
        M("Oh, you're Cherrie."),
        N("Good \"oh\" or bad \"oh\"?"),
        M("Curious \"oh\"."),
        N("I'll accept that."),
        M("I'm still learning everyone."),
        N("You came from the city, didn't you?"),
        M("Is it that obvious?"),
        N("You looked surprised when someone waved at you from across the street."),
        M("In the city, that usually means danger or flyers."),
        Esc(
            Op("People here are very friendly.",
               M("People here are very friendly."), N("We try. Sometimes aggressively.")),
            Op("I'm not used to being noticed.",
               M("I'm not used to being noticed."), N("It can feel strange. But it can also feel like being held."))),
        M("That's a nice way to put it."),
        N("I'm a florist. Making things sound gentle is half my job."),
    };

    static LinhaDialogo[] Cherrie2() => new[] {
        N("How are you settling in?"),
        M("Honestly? Slowly."),
        N("Slowly is allowed."),
        M("The city was loud, but predictable. Here everything is quiet, but somehow everyone knows everything."),
        N("That is the countryside's special talent."),
        M("I don't know if I belong here yet."),
        N("Belonging takes time. Like plants."),
        M("Did you just compare me to a plant?"),
        N("Lovingly."),
        M("Then fine."),
        N("Some plants panic when moved too."),
        M("Plants panic?"),
        N("In their own leafy way."),
        Esc(
            Op("So I just need time?",
               M("So I just need time?"), N("Time, patience, and maybe fewer expectations.")),
            Op("And water?",
               M("And water?"), N("Definitely water. You city people forget basic survival sometimes."))),
        M("You're very comforting."),
        N("Thank you. I weaponize softness."),
    };

    static LinhaDialogo[] Cherrie3() => new[] {
        N("The café feels different now."),
        M("Different good or different bad?"),
        N("Different alive."),
        M("That's good, I think."),
        N("It is. Before, this road felt like it was holding its breath."),
        M("That's a lot of pressure."),
        N("Sorry."),
        M("No, I get it. I wanted a new life, but I didn't know this place already had one."),
        N("And now you're part of it."),
        M("That still sounds strange."),
        N("Most true things do at first."),
        Esc(
            Op("I'm glad you're across the road.",
               M("I'm glad you're across the road."), N("Me too. It makes friendship very convenient.")),
            Op("You made this easier.",
               M("You made this easier."), N("Then I'm really glad."))),
        M("That was dangerously sincere."),
        N("I know. I'll recover."),
    };

    // ── ALIEN ────────────────────────────────────────────────────────────────
    static LinhaDialogo[] Alien1() => new[] {
        N("Hello. I am having a normal day."),
        M("That's an unusual way to start a conversation."),
        N("Thank you. I practiced sounding relaxed."),
        M("Did it work?"),
        N("I believe so. My shoulders are positioned casually."),
        M("Good for them."),
        N("Are you also a local human?"),
        M("Not exactly. I moved here from the city."),
        N("Ah. A relocation story. I have one too."),
        M("You do?"),
        N("Yes. Once, I moved from one room to another because a chair was watching me."),
        M("The chair was watching you?"),
        N("Emotionally."),
        M("Right."),
        N("Is that a normal story?"),
        Esc(
            Op("Almost. Maybe leave out the chair.",
               M("Almost. Maybe leave out the chair."), N("Understood. The chair will be removed from the narrative."),
               M("Great."), N("Suspicious object excluded.")),
            Op("Honestly, I've heard worse.",
               M("Honestly, I've heard worse."), N("Comforting. Human lives are more chaotic than expected."))),
        N("I am also adapting to this countryside."),
        M("Same."),
        N("Good. We can both pretend to understand grass."),
        M("I don't think anyone understands grass."),
        N("Excellent. Then I am blending in."),
    };

    static LinhaDialogo[] Alien2() => new[] {
        N("Millie, I require help with casual conversation."),
        M("This should be good."),
        N("I tried speaking to Arnold."),
        M("And?"),
        N("I told him a funny story."),
        M("What story?"),
        N("The one where I accidentally entered a shed, panicked, and pretended to be a rake."),
        M("You pretended to be a rake?"),
        N("Poorly. Arnold said, \"That rake has terrible posture.\""),
        M("That sounds like Arnold."),
        N("Was the story too strange?"),
        M("A little."),
        N("Hm. I also had one about a pigeon stealing my dignity."),
        M("How did a pigeon steal your dignity?"),
        N("Slowly."),
        M("Maybe don't lead with that one either."),
        Esc(
            Op("Try telling a simpler story.",
               M("Try telling a simpler story."), N("Like what?"), M("Something normal. Weather, food, town gossip."),
               N("I once saw a cloud shaped like guilt."), M("Close enough.")),
            Op("Ask people questions instead.",
               M("Ask people questions instead."), N("So I should not tell them about the rake?"),
               M("Not immediately."), N("Human timing is cruel.")),
            Op("Honestly, keep the pigeon story.",
               M("Honestly, keep the pigeon story."), N("You liked it?"),
               M("I'm curious against my will."), N("Excellent. The pigeon remains useful."))),
        N("So normal humans do not always share strange personal events?"),
        M("They do. They just usually wait until friendship happens first."),
        N("How do I know friendship has happened?"),
        M("If someone hears the rake story and still talks to you."),
        N("Then Arnold and I are close."),
        M("I would not go that far."),
    };

    static LinhaDialogo[] Alien3() => new[] {
        N("Millie, I have improved."),
        M("That sounds dangerous."),
        N("Today I spoke to Cherrie for seven minutes and did not mention chairs, rakes, or pigeons."),
        M("Impressive."),
        N("I only told her about the time I got trapped inside a coat."),
        M("How?"),
        N("The sleeves betrayed me."),
        M("Naturally."),
        N("She laughed. Is laughter good?"),
        M("Usually."),
        N("Then I may be becoming normal."),
        M("Let's not rush."),
        N("I also tried to give Roberto advice."),
        M("About what?"),
        N("His truck. I told him vehicles respond well to praise."),
        M("And?"),
        N("He patted the steering wheel and said, \"She does her best.\""),
        M("That actually sounds useful."),
        N("I was shocked too."),
        Esc(
            Op("Maybe your weirdness helps people.",
               M("Maybe your weirdness helps people."), N("That is unexpected."),
               M("Most good things are."), N("I will write that down in my normal human notebook.")),
            Op("You're still terrible at being normal.",
               M("You're still terrible at being normal."), N("But better?"),
               M("Slightly."), N("Progress. Horrible, but welcome.")),
            Op("Maybe normal is overrated.",
               M("Maybe normal is overrated."), N("That would explain why no one here is good at it."),
               M("Exactly."))),
        N("I thought humans wanted everyone to act the same."),
        M("Some do."),
        N("But not here?"),
        M("Here we have Arnold, Roberto, Cherrie, and you. So clearly not."),
        N("Then perhaps I do not need to be completely normal."),
        M("Please don't be."),
        N("Good. Because I still have the pigeon story."),
        M("I knew it wasn't over."),
        N("It never is. The pigeon remembers me."),
    };
}
