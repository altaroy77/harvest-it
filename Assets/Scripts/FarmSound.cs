using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmSound
    {
        private readonly AudioSource wind, field, birds, skylark, foley, feet, cues;
        private AudioSource engine, cargo;
        private readonly AudioClip[] sickle = Bank("Sickle", 3);
        private readonly AudioClip[] scythe = Bank("Scythe", 3);
        private readonly AudioClip[] stalks = Bank("Lift", 3);
        private readonly AudioClip[] grass = Bank("Grass", 6);
        private readonly AudioClip[] lane = Bank("Lane", 5);
        private readonly AudioClip[] wood = Bank("Wood", 4);
        private readonly AudioClip paper = Recording("Paper");
        private readonly AudioClip sack = Recording("Sack");
        private readonly AudioClip latch = Recording("Latch");
        private readonly AudioClip birdCall = Recording("Skylark");
        private int lastCut = -1, lastLift = -1, lastStep = -1;
        private float callAgain = 4f;
        private bool muted;

        internal FarmSound(Transform listener)
        {
            wind = Source(listener, 0f, .18f, Recording("Wind"));
            field = Source(listener, 0f, 0f, Recording("Field"));
            birds = Source(listener, 0f, .09f, Recording("Birds"));
            skylark = Source(new GameObject("Skylark over the field").transform, 1f, .24f);
            skylark.minDistance = 13f;
            skylark.maxDistance = 92f;
            foley = Source(listener, 0f, .71f);
            feet = Source(listener, 0f, .48f);
            cues = Source(listener, 0f, .40f);
            wind.Play();
            field.Play();
            birds.Play();
        }

        internal void AttachVan(Transform van)
        {
            engine = Source(van, 1f, 0f, Recording("Engine"));
            engine.minDistance = 3.5f;
            engine.maxDistance = 66f;
            cargo = Source(van, 1f, .83f);
            cargo.minDistance = 2.5f;
            cargo.maxDistance = 24f;
            engine.mute = cargo.mute = muted;
        }

        internal void UpdateAmbience(Vector3 position, bool nearWheat, float clock, float delta)
        {
            float yard = 1f - Mathf.InverseLerp(9f, 46f, HorizontalDistance(position, FarmPlan.Barn));
            float gust = .9f + .11f * Mathf.Sin(clock * .37f) + .09f * Mathf.Sin(clock * .19f + .9f);
            bool inside = FarmPlan.InBarn(position) || FarmPlan.InWorkshop(position);
            float outside = inside ? .34f : 1f;
            wind.volume = Mathf.MoveTowards(wind.volume, (.17f - yard * .044f) * gust * outside, delta * .14f);
            field.volume = Mathf.MoveTowards(field.volume, nearWheat ? .28f * gust : 0f, delta * .16f);
            birds.volume = Mathf.MoveTowards(birds.volume, (.04f + yard * .066f) * outside, delta * .09f);
            if (clock >= callAgain && !inside)
            {
                Vector2 side = UnityEngine.Random.insideUnitCircle.normalized * 22f;
                skylark.transform.position = position + new Vector3(side.x, 13f, side.y);
                Play(skylark, birdCall, nearWheat ? .84f : .45f);
                callAgain = clock + UnityEngine.Random.Range(35f, 70f);
            }
        }

        internal void Truck(bool moving, float pace, float delta)
        {
            engine.pitch = Mathf.Lerp(.93f, 1.055f, Mathf.Clamp01(pace));
            engine.volume = Mathf.MoveTowards(engine.volume, moving ? .38f : 0f, delta * .64f);
            if (moving && !engine.isPlaying)
                engine.Play();
            else if (!moving && engine.volume <= 0f && engine.isPlaying)
                engine.Stop();
        }

        internal void SetPaused(bool paused)
        {
            if (paused)
                engine.Pause();
            else
                engine.UnPause();
        }

        internal void SetMuted(bool value)
        {
            muted = value;
            wind.mute = field.mute = birds.mute = skylark.mute = foley.mute = feet.mute = cues.mute = value;
            if (engine != null)
                engine.mute = cargo.mute = value;
        }

        internal void Cut(bool withScythe, int wheat) =>
            Play(foley, Choose(withScythe ? scythe : sickle, ref lastCut), .43f + .24f * Mathf.Clamp01(wheat / 18f), .025f);

        internal void Gather() => Play(foley, Choose(stalks, ref lastLift), .57f, .025f);
        internal void Land(Vector3 position) => Step(position, false);

        internal void Step(Vector3 position, bool running)
        {
            bool road = FarmPlan.OnBarnRamp(position) || FarmLandscape.NearRoad(new Vector2(position.x, position.z));
            AudioClip[] surface = OnBarnBoards(position) ? wood : road ? lane : grass;
            Play(feet, Choose(surface, ref lastStep), running ? .81f : .63f, .039f);
        }

        internal void ReadLetter() => Play(foley, paper, .65f);
        internal void Store(bool looseWheat)
        {
            if (looseWheat)
                Gather();
            else
                Play(foley, sack, .66f, .03f);
        }
        internal void LoadVan(bool looseWheat) =>
            Play(cargo, looseWheat ? Choose(stalks, ref lastLift) : sack, .78f, .028f);
        internal void CloseVan() => Play(cargo, latch, .68f, .018f);
        internal void Coins() => Play(cues, paper, .36f);
        internal void Unlock() => Play(cues, paper, .49f);

        private static bool OnBarnBoards(Vector3 position)
        {
            Vector3 local = position-FarmPlan.Barn;
            bool sill = local.z > FarmPlan.BarnFront && local.z < FarmPlan.BarnSillEnd &&
                Mathf.Abs(local.x-FarmPlan.BarnMid) < FarmPlan.BarnGateHalf;
            return FarmPlan.InWorkshop(position) || FarmPlan.InBarn(position) || sill || FarmPlan.OnLoadingDeck(position);
        }

        private static AudioSource Source(Transform parent, float spatial, float volume, AudioClip loop = null)
        {
            AudioSource audio = parent.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = spatial;
            audio.dopplerLevel = 0f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.volume = volume;
            audio.loop = loop != null;
            audio.clip = loop;
            return audio;
        }

        private static AudioClip Recording(string name) => Resources.Load<AudioClip>("FarmAudio/" + name);

        private static AudioClip[] Bank(string name, int variants)
        {
            var clips = new AudioClip[variants];
            for (int i = 0; i < clips.Length; i++)
                clips[i] = Recording(name + i);
            return clips;
        }

        private static AudioClip Choose(AudioClip[] bank, ref int last)
        {
            int pick = UnityEngine.Random.Range(0, bank.Length - 1);
            if (last < 0 || last >= bank.Length)
                pick = UnityEngine.Random.Range(0, bank.Length);
            else if (pick >= last)
                pick++;
            last = pick;
            return bank[pick];
        }

        private static void Play(AudioSource source, AudioClip clip, float gain, float pitchVariation = 0f)
        {
            if (clip == null)
                return;
            source.pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
            source.PlayOneShot(clip, gain);
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b) =>
            Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    }
}
