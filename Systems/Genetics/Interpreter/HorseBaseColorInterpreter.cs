using System;
using System.Linq;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace Vintagestory.GameContent
{
    public class HorseBaseColorInterpreter : IGeneInterpreter
    {
        public string Name => "HorseBaseColor";

        // Known viable: SB1, W15, W19, W20, W32, W34, W35
        public static string[] LethalKIT = ["donkey-white", "donkey-spotting", "W1", "W2", "W3", "W4", "W5", "W6", "W7", "W8", "W9", "W10", "W11", "W13", "W14", "W16", "W17", "W18", "W21", "W22", "W23", "W24", "W25", "W26", "W27", "W28", "W30", "W31", "W33"];

        protected string? material = null;

        public static VSColor EUMELANIN = VSColor.FromARGB(0xFFc19d64);
        public static VSColor PHEOMELANIN = VSColor.FromARGB(0xFFe4c077);
        public static VSColor DIRT = VSColor.FromARGB(0xFFDAD5D1);

        // Colors computed as the average in the (adult) texture pixels from x = 15 y = 98 to 56, 154
        protected BlendedOverlayTexture BlackBase;
        protected VSColor BlackBaseColor = VSColor.FromARGB(0XFF232121);
        protected BlendedOverlayTexture DarkChocolateBase;
        protected VSColor DarkChocolateBaseColor = VSColor.FromARGB(0XFF3f2b20);
        protected BlendedOverlayTexture LightChocolateBase;
        protected VSColor LightChocolateBaseColor = VSColor.FromARGB(0XFF523828);
        protected BlendedOverlayTexture BayBase;
        protected VSColor BayBaseColor = VSColor.FromARGB(0XFF6e401d);
        protected BlendedOverlayTexture SorrelBase;
        protected VSColor SorrelBaseColor = VSColor.FromARGB(0XFF954815);
        protected BlendedOverlayTexture GoldenBase;
        protected VSColor GoldenBaseColor = VSColor.FromARGB(0XFFc48f56);
        protected BlendedOverlayTexture CreamyBase;
        protected VSColor CreamyBaseColor = VSColor.FromARGB(0xFFdeccb8);
        protected BlendedOverlayTexture WhiteBase;
        protected VSColor WhiteBaseColor = VSColor.FromARGB(0XFFe1d5d3);

        protected BlendedOverlayTexture BlackMane;
        protected VSColor BlackManeColor = VSColor.FromARGB(0xff1e2324);
        protected BlendedOverlayTexture BlueBlackMane;
        protected VSColor BlueBlackManeColor = VSColor.FromARGB(0xff1a1919);

        protected BlendedOverlayTexture SorrelMane;
        protected VSColor SorrelManeColor = VSColor.FromARGB(0XFF84380d);
        protected BlendedOverlayTexture AuburnMane;
        protected VSColor AuburnManeColor = VSColor.FromARGB(0XFF774729);
        protected BlendedOverlayTexture LiverMane;
        protected VSColor LiverManeColor = VSColor.FromARGB(0XFF583c2c);
        protected BlendedOverlayTexture DarkBrownMane;
        protected VSColor DarkBrownManeColor = VSColor.FromARGB(0XFF332621);

        protected BlendedOverlayTexture WhiteMane;
        protected VSColor WhiteManeColor = VSColor.FromARGB(0XFFc0bfb7);
        protected BlendedOverlayTexture MouseGrayMane;
        protected VSColor MouseGrayManeColor = VSColor.FromARGB(0XFF483f36);
        protected BlendedOverlayTexture GoldenMane;
        protected VSColor GoldenManeColor = VSColor.FromARGB(0XFFdcc7af);
        protected BlendedOverlayTexture FlaxenMane;
        protected VSColor FlaxenManeColor = VSColor.FromARGB(0XFFe7d0b3);
        protected BlendedOverlayTexture PerlinoMane;
        protected VSColor PerlinoManeColor = VSColor.FromARGB(0XFFa28669);
        protected BlendedOverlayTexture DarkPerlinoMane;
        protected VSColor DarkPerlinoManeColor = VSColor.FromARGB(0XFF734d35);

        protected BlendedOverlayTexture BlackStocking;
        protected BlendedOverlayTexture DarkStocking;
        protected BlendedOverlayTexture GoldenStocking;
        protected BlendedOverlayTexture CreamyStocking;
        protected BlendedOverlayTexture WhiteStocking;

        public HorseBaseColorInterpreter(ICoreAPI api, GenomeType genomeType, JsonObject config, string domain, string sourceForLogging)
        {
            material = config["material"].AsString();

            BlackBase = ReadJsonTexture(api, config, "blackBase", domain, sourceForLogging);
            DarkChocolateBase = ReadJsonTexture(api, config, "darkChocolateBase", domain, sourceForLogging);
            LightChocolateBase = ReadJsonTexture(api, config, "lightChocolateBase", domain, sourceForLogging);
            BayBase = ReadJsonTexture(api, config, "bayBase", domain, sourceForLogging);
            SorrelBase = ReadJsonTexture(api, config, "sorrelBase", domain, sourceForLogging);
            GoldenBase = ReadJsonTexture(api, config, "goldenBase", domain, sourceForLogging);
            CreamyBase = ReadJsonTexture(api, config, "creamyBase", domain, sourceForLogging);
            WhiteBase = ReadJsonTexture(api, config, "whiteBase", domain, sourceForLogging);

            BlackMane = ReadJsonTexture(api, config, "blackMane", domain, sourceForLogging);
            BlueBlackMane = ReadJsonTexture(api, config, "blueblackMane", domain, sourceForLogging);
            SorrelMane = ReadJsonTexture(api, config, "sorrelMane", domain, sourceForLogging);
            AuburnMane = ReadJsonTexture(api, config, "auburnMane", domain, sourceForLogging);
            LiverMane = ReadJsonTexture(api, config, "liverMane", domain, sourceForLogging);
            DarkBrownMane = ReadJsonTexture(api, config, "darkBrownMane", domain, sourceForLogging);
            WhiteMane = ReadJsonTexture(api, config, "whiteMane", domain, sourceForLogging);
            MouseGrayMane = ReadJsonTexture(api, config, "mouseGrayMane", domain, sourceForLogging);
            GoldenMane = ReadJsonTexture(api, config, "goldenMane", domain, sourceForLogging);
            FlaxenMane = ReadJsonTexture(api, config, "flaxenMane", domain, sourceForLogging);
            PerlinoMane = ReadJsonTexture(api, config, "perlinoMane", domain, sourceForLogging);
            DarkPerlinoMane = ReadJsonTexture(api, config, "darkPerlinoMane", domain, sourceForLogging);

            BlackStocking = ReadJsonTexture(api, config, "blackStocking", domain, sourceForLogging);
            DarkStocking = ReadJsonTexture(api, config, "darkStocking", domain, sourceForLogging);
            GoldenStocking = ReadJsonTexture(api, config, "goldenStocking", domain, sourceForLogging);
            CreamyStocking = ReadJsonTexture(api, config, "creamyStocking", domain, sourceForLogging);
            WhiteStocking = ReadJsonTexture(api, config, "whiteStocking", domain, sourceForLogging);
        }

        public BlendedOverlayTexture ReadJsonTexture(ICoreAPI api, JsonObject baseJson, string path, string domain, string sourceForLogging)
        {
            BlendedOverlayTexture? texture = baseJson[path].AsObject<BlendedOverlayTexture>(null, domain)!;
            if (texture == null)
            {
                throw new Exception("Json error: No " + path + " provided for HorseBaseColor on " + sourceForLogging);
            }
            return texture;
        }

        public BlendedOverlayTexture[] ReadJsonTextures(ICoreAPI api, JsonObject baseJson, string path, string domain, string sourceForLogging)
        {
            BlendedOverlayTexture[]? textureVariants = baseJson[path].AsArray<BlendedOverlayTexture>(null, domain)!;
            if (textureVariants == null)
            {
                api.Logger.Warning("Json error: No " + path + " provided for HorseBaseColor on " + sourceForLogging);
            }
            else if (!Array.TrueForAll(textureVariants, x => x != null))
            {
                api.Logger.Warning("Json error: HorseBaseColor interpreter for " + sourceForLogging + " includes an invalid overlay in " + path);
                textureVariants = textureVariants.Where(x => x != null).ToArray();
            }
            return textureVariants ?? [];
        }

        void IGeneInterpreter.Interpret(Genome genome, ITreeAttribute attributes, Random random, object organism)
        {
            ITreeAttribute? geneticsTree = attributes.GetTreeAttribute("genetics");
            ArgumentNullException.ThrowIfNull(geneticsTree);

            if (!geneticsTree.HasAttribute("lightingRandom")) geneticsTree.SetDouble("lightingRandom", random.NextDouble());
            if (!geneticsTree.HasAttribute("pigmentRandom")) geneticsTree.SetDouble("pigmentRandom", random.NextDouble());
            if (!geneticsTree.HasAttribute("fadingRandom")) geneticsTree.SetDouble("fadingRandom", random.NextDouble());
        }


        void IGeneInterpreter.FinalizeSpawn(Genome genome, GeneInitializer? initializer, Random random)
        {
            genome.SetNotHomozygousFor("frame", ["frame"], initializer, "wildtype");

            genome.SetNotHomozygousFor("KIT", LethalKIT, initializer, "wildtype");
            genome.SetNotHomozygousFor("MITF", ["SW3", "Macchiato", "SW5"], initializer, "wildtype");
            genome.SetNotHomozygousFor("PAX3", ["SW4"], initializer, "wildtype");
        }

        bool IGeneInterpreter.IsEmbryonicLethal(Genome genome)
        {
            return genome.HasOnlyAlleles("KIT", LethalKIT)
                || genome.HasOnlyAlleles("MITF", ["SW3", "Macchiato", "SW5"])
                || genome.HasOnlyAlleles("PAX3", ["SW4"])
                // Not strictly speaking _embryonic_ lethal, but while it's unimplemented we really, really, don't want homozygous horses appearing in save files
                || genome.HasOnlyAlleles("frame", "frame");
        }


        // Generates a color with random value between 32 and 40, and low saturation
        public static VSColor GetRandomLighting(double random)
        {
            int v = 32 + (int) (random * 8);
            random = (random * 16) % 1;
            int r = (int)(random * 2) - 2; // slightly less red
            random = (random * 4) % 1;
            int g = (int)(random * 2) - 1;
            random = (random * 4) % 1;
            int b = (int)(random * 4) - 2; // Widen from blue to yellow

            VSColor result = new VSColor(0xFF000000);
            result.R = (byte)(v + r);
            result.G = (byte)(v + g);
            result.B = (byte)(v + b);

            return result;
        }

        protected virtual double GetBasePigmentDensity(Genome genome)
        {
            int density1 = genome.IsHomozygous("pigmentdensity1", "dark") ? 4 : genome.HasAllele("pigmentdensity1", "dark") ? 1 : 0;
            int density2 = genome.IsHomozygous("pigmentdensity2", "dark") ? 3 : genome.HasAllele("pigmentdensity2", "dark") ? 2 : 0;

            return density1 / 4.0 * 0.5 + density2 / 3.0 * 0.5;
        }

        protected virtual VSColor GetBlackBodyColor(Genome genome, double modifier, double random)
        {
            if (genome.IsHomozygous("tyrosinase", "donkey-albino"))
            {
                return new VSColor(0xFFFFFFFF);
            }

            // Gotta have correlation between black shade and red shade, otherwise perlinos get white legs
            double depth = genome.BitwiseFraction("blackdepth") * 0.4 + genome.BitwiseFraction("rufous") * 0.2 + GetBasePigmentDensity(genome) * 0.4;
            depth = depth * 0.9 + random * 0.1;
            random = 10 * random % 1;

            // 20 = pure black, 10 = almost indistinguishable from pure black, 8 = dark chocolate, 5 = milk chocolate
            // For regular black horses, range from 9 to 19
            double concentration = 9 + 10 * depth;

            // Leave out pearl, champagne, and silver for now

            if (genome.HasOnlyAlleles("cream", "cream", "sunshine", "snowdrop", "donkey-ivory"))
            {
                // For smoky cream, concentration up to 1.4
                concentration = 2 * depth - 0.6;
            }
            else if (genome.HasAllele("cream", "cream"))
            {
                // For smoky black, between 7.5 and 17.5
                concentration -= 1.5;

                if (genome.HasAllele("cream", "buttermilk"))
                {
                    concentration *= 0.95;
                }
            }

            concentration *= modifier;

            if (concentration <= 0) return new VSColor(0xFFFFFFFF);

            VSColor color = EUMELANIN;
            color.Rn = (float)Math.Pow(color.Rn, concentration);
            color.Gn = (float)Math.Pow(color.Gn, concentration);
            color.Bn = (float)Math.Pow(color.Bn, concentration);

            return color;
        }

        protected virtual VSColor GetRedBodyColor(Genome genome, double modifier, double random)
        {
            if (genome.IsHomozygous("tyrosinase", "donkey-albino"))
            {
                return new VSColor(0xFFFFFFFF);
            }

            double depth = genome.BitwiseFraction("rufous") * 0.6 + GetBasePigmentDensity(genome) * 0.4;
            depth = depth * 0.9 + random * 0.1;
            random = 10 * random % 1;

            // 20 = coffee, 10 = irish setter, 5 = sienna, 2 = gold, 1 = light sand

            // For regular chestnut horses, range from 3.5 to 8.5
            double concentration = 3.5 + 5 * depth;

            if (genome.HasAllele("mealy", "mealy"))
            {
                concentration *= 0.85;
            }
            if (genome.IsHomozygous("flaxen", "flaxen"))
            {
                concentration -= 0.5;
            }

            // Leave out pearl and champagne for now

            if (genome.HasOnlyAlleles("cream", "cream", "sunshine", "snowdrop", "donkey-ivory"))
            {
                // For cremello, concentration up to 1.4
                concentration = (concentration - 3.5) * 0.4 - 0.6;
            }
            else if (genome.HasAllele("cream", "cream"))
            {
                // For palomino and buckskin, between 1.1 and 2.8 (without flaxen or mealy or buttermilk)
                concentration *= 0.33;

                if (genome.HasAllele("cream", "buttermilk"))
                {
                    concentration *= 0.5;
                }
            }

            concentration *= modifier;

            if (concentration <= 0) return new VSColor(0xFFFFFFFF);

            VSColor color = PHEOMELANIN;
            color.Rn = (float)Math.Pow(color.Rn, concentration);
            color.Gn = (float)Math.Pow(color.Gn, concentration);
            color.Bn = (float)Math.Pow(color.Bn, concentration);

            return color;
        }

        protected virtual VSColor GetRedManeColor(Genome genome, double modifier, double random)
        {
            double pigment = modifier;

            // Double-dilutes
            if (genome.HasOnlyAlleles("cream", "cream", "sunshine", "snowdrop", "donkey-ivory"))
            {
                pigment *= 0.1;
            }
            else if (genome.HasAllele("cream", "cream"))
            {
                pigment *= 0.2;
            }

            if (genome.IsHomozygous("flaxen", "flaxen"))
            {
                pigment *= 0.18;
            }
            else if (genome.HasAllele("flaxen", "flaxen"))
            {
                pigment *= 0.95;
            }

            return GetRedBodyColor(genome, pigment, random);
        }

        protected virtual VSColor GetBlackManeColor(Genome genome, double modifier, double random)
        {
            return GetBlackBodyColor(genome, 1.3 * modifier, random);
        }

        protected void AddBaseTexture(Genome genome, ITreeAttribute attributes, ref List<BlendedOverlayTexture> overlays)
        {
            VSColor baseColor = new VSColor(0xFFFFFFFF);

            double randomShade = attributes.GetDouble("pigmentRandom");
            double randomFade = attributes.GetDouble("fadingRandom");
            double randomLight = attributes.GetDouble("lightingRandom");

            bool redBased = !genome.HasAllele("extension", "wildtype");

            if (!redBased && genome.IsHomozygous("agouti", "black"))
            {
                VSColor black = GetBlackBodyColor(genome, 1, randomShade);

                // Hair tips faded out
                double fading = 0.7 * randomFade;
                VSColor fadedBlack = GetBlackBodyColor(genome, 1 - fading, randomShade);
                float fadeOpacity = (float) (0.3 * (randomFade * 100 % 1));

                baseColor.AsInt = ColorUtil.ColorOverlay(black.AsInt, fadedBlack.AsInt, fadeOpacity);
            }
            else
            {
                baseColor = GetRedBodyColor(genome, 1, randomShade);
            }
            baseColor.AsInt = ColorBlend.Multiply(baseColor.AsInt, DIRT.AsInt);
            baseColor.AsInt = ColorBlend.Add(baseColor.AsInt, GetRandomLighting(randomLight).AsInt);

            // Choose which noise texture to use as a base. Aim for one similar in color.
            if (baseColor.R >= WhiteBaseColor.R && baseColor.G >= WhiteBaseColor.G && baseColor.B >= WhiteBaseColor.B)
            {
                overlays.Add(WhiteBase);
                return;
            }
            BlendedOverlayTexture body;
            if (baseColor.R >= (CreamyBaseColor.R + WhiteBaseColor.R) / 2
                && baseColor.G >= (CreamyBaseColor.G + WhiteBaseColor.G) / 2 
                && baseColor.B >= (CreamyBaseColor.B + WhiteBaseColor.B) / 2)
            {
                body = WhiteBase.Clone();
                body.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, WhiteBaseColor.AsInt));
            }
            else if (baseColor.R >= (CreamyBaseColor.R + GoldenBaseColor.R) / 2 
                && baseColor.G >= (CreamyBaseColor.G + GoldenBaseColor.G) / 2 
                && baseColor.B >= (CreamyBaseColor.B + GoldenBaseColor.B) / 2)
            {
                body = CreamyBase.Clone();
                body.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, CreamyBaseColor.AsInt));
            }
            else if (baseColor.R >= (SorrelBaseColor.R + GoldenBaseColor.R) / 2 
                && baseColor.G >= (SorrelBaseColor.G + GoldenBaseColor.G) / 2 
                && baseColor.B >= (SorrelBaseColor.B + GoldenBaseColor.B) / 2)
            {
                body = GoldenBase.Clone();
                body.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, GoldenBaseColor.AsInt));
            }
            else if (baseColor.R <= (BlackBaseColor.R + DarkChocolateBaseColor.R) / 2 
                && baseColor.G <= (BlackBaseColor.G + DarkChocolateBaseColor.G) / 2 
                && baseColor.B <= (BlackBaseColor.B + DarkChocolateBaseColor.B) / 2)
            {
                body = BlackBase.Clone();
                body.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, BlackBaseColor.AsInt));
            }
            else if (baseColor.R <= (LightChocolateBaseColor.R + DarkChocolateBaseColor.R) / 2 
                && baseColor.G <= (LightChocolateBaseColor.G + DarkChocolateBaseColor.G) / 2)
            {
                body = DarkChocolateBase.Clone();
                body.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, DarkChocolateBaseColor.AsInt));
            }
            else if (baseColor.R >= (LightChocolateBaseColor.R + BayBaseColor.R) / 2 
                && baseColor.G <= (LightChocolateBaseColor.G + BayBaseColor.G) / 2 )
            {
                body = LightChocolateBase.Clone();
                body.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, LightChocolateBaseColor.AsInt));
            }
            else if (baseColor.R >= (SorrelBaseColor.R + BayBaseColor.R) / 2 || baseColor.R > 2 * baseColor.G)
            {
                body = SorrelBase.Clone();
                body.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, SorrelBaseColor.AsInt));
            }
            else
            {
                body = BayBase.Clone();
                body.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, BayBaseColor.AsInt));
            }
            overlays.Add(body);
        }

        protected void AddManeTexture(Genome genome, ITreeAttribute attributes, ref List<BlendedOverlayTexture> overlays)
        {
            double randomShade = attributes.GetDouble("pigmentRandom");
            double randomLight = attributes.GetDouble("lightingRandom");

            bool redBased = !genome.HasAllele("extension", "wildtype");
            VSColor maneColor = redBased ? GetRedManeColor(genome, 1, randomShade) : GetBlackManeColor(genome, 1, randomShade);

            // So dark black that it looks blue
            if (maneColor.R < 2 && maneColor.G < 2 && maneColor.B < 2)
            {
                overlays.Add(BlueBlackMane);
                return;
            }

            // Use the existing texture if the mane is the same shade
            VSColor baseColor = redBased || genome.HasAllele("agouti", "wildtype") ? GetRedBodyColor(genome, 1, randomShade) : GetBlackBodyColor(genome, 1, randomShade);
            if (VSColor.ApproximatelyEqual(maneColor, baseColor, 2)) return;

            VSColor color = new VSColor(ColorBlend.Multiply(maneColor.AsInt, DIRT.AsInt));
            color.AsInt = ColorBlend.Add(color.AsInt, GetRandomLighting(randomLight).AsInt);

            // Light
            if (color.R >= WhiteBaseColor.R && color.G >= WhiteBaseColor.G && color.B >= WhiteBaseColor.B)
            {
                overlays.Add(WhiteMane);
                return;
            }
            BlendedOverlayTexture mane;
            if (baseColor.R >= WhiteBaseColor.R
                && baseColor.G >= (FlaxenManeColor.G + WhiteBaseColor.G) / 2 
                && baseColor.B >= (FlaxenManeColor.B + WhiteBaseColor.B) / 2)
            {
                mane = WhiteBase.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(baseColor.AsInt, WhiteBaseColor.AsInt));
            }
            else if (color.R >= (FlaxenManeColor.R + GoldenManeColor.R) / 2 
                && color.G >= (FlaxenManeColor.G + GoldenManeColor.G) / 2 
                && color.B >= (FlaxenManeColor.B + GoldenManeColor.B) / 2)
            {
                mane = FlaxenMane.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, FlaxenManeColor.AsInt));
            }
            else if (color.R >= (PerlinoManeColor.R + GoldenManeColor.R) / 2 
                && color.G >= (PerlinoManeColor.G + GoldenManeColor.G) / 2 
                && color.B >= (PerlinoManeColor.B + GoldenManeColor.B) / 2)
            {
                mane = GoldenBase.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, GoldenManeColor.AsInt));
            }
            // This texture looks good on horses with light bodies and dark manes
            else if (color.R > DarkBrownManeColor.R - 30 && color.R < DarkBrownManeColor.R + 30
                && color.G > DarkBrownManeColor.G - 30 && color.G < DarkBrownManeColor.G + 30
                && color.B > DarkBrownManeColor.B - 30 && color.B < DarkBrownManeColor.B + 30
                && baseColor.R + baseColor.G + baseColor.B > maneColor.R + maneColor.G + maneColor.B + 150)
            {
                mane = DarkBrownMane.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, DarkBrownManeColor.AsInt));
            }
            // Dark to gray to red
            else if (color.R <= (BlackManeColor.R + MouseGrayManeColor.R) / 2 
                && color.G <= (BlackManeColor.G + MouseGrayManeColor.G) / 2 
                && color.B <= (BlackManeColor.B + MouseGrayManeColor.B) / 2)
            {
                mane = BlackMane.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, BlackManeColor.AsInt));
            }
            else if (color.R <= (LiverManeColor.R + MouseGrayManeColor.R) / 2 
                && color.G >= (LiverManeColor.G + MouseGrayManeColor.G) / 2 
                && color.B >= (LiverManeColor.B + MouseGrayManeColor.B) / 2)
            {
                mane = MouseGrayMane.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, MouseGrayManeColor.AsInt));
            }
            else if (color.R <= (LiverManeColor.R + DarkPerlinoManeColor.R) / 2 
                && color.G <= (LiverManeColor.G + DarkPerlinoManeColor.G) / 2 
                && color.B <= (LiverManeColor.B + DarkPerlinoManeColor.B) / 2)
            {
                mane = LiverMane.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, LiverManeColor.AsInt));
            }
            else if (color.G >= (AuburnManeColor.G + DarkPerlinoManeColor.G) / 2 
                && color.B >= (AuburnManeColor.B + DarkPerlinoManeColor.B) / 2)
            {
                mane = DarkPerlinoMane.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, DarkPerlinoManeColor.AsInt));
            }
            else if (color.G >= (AuburnManeColor.G + SorrelManeColor.G) / 2 
                && color.B >= (AuburnManeColor.B + SorrelManeColor.B) / 2)
            {
                mane = AuburnMane.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, AuburnManeColor.AsInt));
            }
            else
            {
                mane = SorrelMane.Clone();
                mane.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, SorrelManeColor.AsInt));
            }
            overlays.Add(mane);
        }

        protected void AddLegPoints(Genome genome, ITreeAttribute attributes, ref List<BlendedOverlayTexture> overlays)
        {
            // No points for chestnuts
            if (!genome.HasAllele("extension", "wildtype")) return;

            double randomShade = attributes.GetDouble("pigmentRandom");
            double randomLight = attributes.GetDouble("lightingRandom");

            VSColor color = GetBlackBodyColor(genome, 1.4, randomShade);

            if (genome.IsHomozygous("agouti", "black"))
            {
                VSColor baseColor = GetBlackBodyColor(genome, 1, randomShade);

                // Don't bother drawing black on identical black
                if (VSColor.ApproximatelyEqual(color, baseColor, 5)) return;

                baseColor.AsInt = ColorBlend.Multiply(baseColor.AsInt, DIRT.AsInt);
                baseColor.AsInt = ColorBlend.Add(baseColor.AsInt, GetRandomLighting(randomLight).AsInt);

                // Both would show as unchanged white, so skip
                if (baseColor.R >= WhiteBaseColor.R && baseColor.G >= WhiteBaseColor.G && baseColor.B >= WhiteBaseColor.B) return;
            }

            color.AsInt = ColorBlend.Multiply(color.AsInt, DIRT.AsInt);
            color.AsInt = ColorBlend.Add(color.AsInt, GetRandomLighting(randomLight).AsInt);

            BlendedOverlayTexture points;
            // Choose which noise texture to use as a base. Aim for one similar in color.
            if (color.R >= WhiteBaseColor.R && color.G >= WhiteBaseColor.G && color.B >= WhiteBaseColor.B)
            {
                overlays.Add(WhiteStocking);
                return;
            }
            BlendedOverlayTexture body;
            if (color.R >= (CreamyBaseColor.R + WhiteBaseColor.R) / 2
                && color.G >= (CreamyBaseColor.G + WhiteBaseColor.G) / 2 
                && color.B >= (CreamyBaseColor.B + WhiteBaseColor.B) / 2)
            {
                points = WhiteStocking.Clone();
                points.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, WhiteBaseColor.AsInt));
            }
            if (color.R >= (CreamyBaseColor.R + GoldenBaseColor.R) / 2 
                && color.G >= (CreamyBaseColor.G + GoldenBaseColor.G) / 2 
                && color.B >= (CreamyBaseColor.B + GoldenBaseColor.B) / 2)
            {
                points = CreamyStocking.Clone();
                points.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, CreamyBaseColor.AsInt));
            }
            else if (color.R >= SorrelBaseColor.R && color.G >= SorrelBaseColor.G && color.B >= SorrelBaseColor.B)
            {
                points = GoldenStocking.Clone();
                points.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, GoldenBaseColor.AsInt));
            }
            else if (color.R <= (BlackBaseColor.R + DarkChocolateBaseColor.R) / 2 
                && color.G <= (BlackBaseColor.G + DarkChocolateBaseColor.G) / 2 
                && color.B <= (BlackBaseColor.B + DarkChocolateBaseColor.B) / 2)
            {
                points = BlackStocking.Clone();
                points.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, BlackBaseColor.AsInt));
            }
            else
            {
                points = DarkStocking.Clone();
                points.ColorShift = new VSColor(ColorBlend.GrainExtract(color.AsInt, DarkChocolateBaseColor.AsInt));
            }
            overlays.Add(points);
        }

        void IGeneInterpreter.GatherTextureOverlays(Genome genome, ITreeAttribute attributes, ref List<BlendedOverlayTexture>? overlays, string material, ref bool replaceBaseTexture)
        {
            if (this.material != null && material != this.material) return;

            ITreeAttribute? geneticsTree = attributes.GetTreeAttribute("genetics");
            ArgumentNullException.ThrowIfNull(geneticsTree);

            overlays ??= new();
            replaceBaseTexture = true;
            AddBaseTexture(genome, geneticsTree, ref overlays);
            AddManeTexture(genome, geneticsTree, ref overlays);
            AddLegPoints(genome, geneticsTree, ref overlays);
        }
    }
}
