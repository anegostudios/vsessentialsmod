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
    public record struct TobianoPhenotype
    {
        public float Coverage;
        public int SpotSize;
        public int Spread;
    }

    public class HorsePintoPatternInterpreter : IGeneInterpreter
    {
        public string Name => "HorsePintoPattern";


        // Known viable: SB1, W15, W19, W20, W32, W34, W35
        public static string[] LethalKIT = ["donkey-white", "donkey-spotting", "W1", "W2", "W3", "W4", "W5", "W6", "W7", "W8", "W9", "W10", "W11", "W13", "W14", "W16", "W17", "W18", "W21", "W22", "W23", "W24", "W25", "W26", "W27", "W28", "W30", "W31", "W33"];

        protected string? material = null;

        protected BlendedOverlayTexture[] Tobiano;
        protected TobianoPhenotype[] TobianoPhenotypes;


        public HorsePintoPatternInterpreter(ICoreAPI api, GenomeType genomeType, JsonObject config, string domain, string sourceForLogging)
        {
            material = config["material"].AsString();

            Tobiano = ReadJsonTextures(api, config, "tobiano", domain, sourceForLogging);
            TobianoPhenotypes = config["tobiano"].AsArray<TobianoPhenotype>();
        }

        public BlendedOverlayTexture[] ReadJsonTextures(ICoreAPI api, JsonObject baseJson, string path, string domain, string sourceForLogging)
        {
            BlendedOverlayTexture[]? textureVariants = baseJson[path].AsArray<BlendedOverlayTexture>(null, domain)!;
            if (textureVariants == null)
            {
                api.Logger.Warning("Json error: No " + path + " provided for HorsePintoPattern on " + sourceForLogging);
            }
            else if (!Array.TrueForAll(textureVariants, x => x != null))
            {
                throw new Exception("Json error: HorsePintoPattern interpreter for " + sourceForLogging + " includes an invalid overlay in " + path);
            }
            return textureVariants ?? [];
        }

        void IGeneInterpreter.Interpret(Genome genome, ITreeAttribute attributes, Random random, object organism)
        {
            ITreeAttribute? geneticsTree = attributes.GetTreeAttribute("genetics");
            ArgumentNullException.ThrowIfNull(geneticsTree);

            if (geneticsTree.HasAttribute("spotSize")) return;

            if (genome.HasAllele("tobiano", "tobiano")) {
                bool homozygous = genome.IsHomozygous("tobiano", "tobiano");

                float whiteBoost = genome.BitwiseFraction("whiteboost");
                float splashBoost = genome.BitwiseFraction("splashboost");
                float sabinoBoost = genome.BitwiseFraction("sabinoboost");

                

                bool red = !genome.HasAllele("extension", "wildtype");
                bool black = !red && !genome.HasAllele("agouti", "wildtype");


                float spread = 8 - 2 * splashBoost - 2 * whiteBoost + 2 * random.NextSingle() - 1;
                float spotSize = 8 - 2 * sabinoBoost - 2 * whiteBoost + 2 * random.NextSingle() - 1;

                if (homozygous) spread -= 2;

                if (red)
                {
                    spotSize -= 0.5f;
                }
                else if (black)
                {
                    spotSize += 0.5f;
                }

                // Dominant reductions to the amount of white, AKA increases to the amount of color
                if (genome.HasAllele("white-suppression", "cryptic"))
                {
                    spotSize += 4;
                    spread += 2;
                }
                else if (genome.HasAllele("white-suppression", "major"))
                {
                    spotSize += 3;
                    spread += 1;
                }
                else if (genome.HasAllele("white-suppression", "moderate"))
                {
                    spotSize += 2;
                    spread += 1;
                }
                else if (genome.IsHomozygous("white-suppression", "minor"))
                {
                    spotSize += 1.5f;
                }
                else if (genome.HasAllele("white-suppression", "minor"))
                {
                    spotSize += 1;
                }

                if (genome.IsHomozygous("frame", "oddwhite"))
                {
                    spotSize -= 2;
                }
                else if (genome.HasAllele("frame", "oddwhite"))
                {
                    spotSize -= 1;
                }

                // With these values:
                // Spot size: min 0.5, max 13.5
                // Spread: min 1, max 11

                // White coverage goes unused for now, until there are more textures
                // Find closest texture
                int closest = 0;
                float bestDistance = (spotSize - TobianoPhenotypes[0].SpotSize) * (spotSize - TobianoPhenotypes[0].SpotSize) + (spread - TobianoPhenotypes[0].Spread) * (spread - TobianoPhenotypes[0].Spread);
                for (int i = 1; i < TobianoPhenotypes.Length; ++i)
                {
                    float distance = (spotSize - TobianoPhenotypes[i].SpotSize) * (spotSize - TobianoPhenotypes[i].SpotSize) + (spread - TobianoPhenotypes[i].Spread) * (spread - TobianoPhenotypes[i].Spread);
                    if (distance < bestDistance)
                    {
                        closest = i;
                        bestDistance = distance;
                    }
                }

                // Now store exactly these values as our final phenotype. This is to prevent texture changes later on.
                TobianoPhenotype chosen = TobianoPhenotypes[closest];
                geneticsTree.SetInt("spotSize", chosen.SpotSize);
                geneticsTree.SetInt("pintoSpread", chosen.Spread);
                geneticsTree.SetFloat("tobianoCoverage", chosen.Coverage);
            }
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


        void IGeneInterpreter.GatherTextureOverlays(Genome genome, ITreeAttribute attributes, ref List<BlendedOverlayTexture>? overlays, string material, ref bool replaceBaseTexture)
        {
            if (this.material != null && material != this.material) return;

            ITreeAttribute? geneticsTree = attributes.GetTreeAttribute("genetics");
            ArgumentNullException.ThrowIfNull(geneticsTree);

            overlays ??= new();

            if (genome.HasAllele("tobiano", "tobiano")) {
                TobianoPhenotype phenotype = new TobianoPhenotype()
                {
                    Spread = geneticsTree.GetInt("pintoSpread"),
                    SpotSize = geneticsTree.GetInt("spotSize"),
                    Coverage = geneticsTree.GetFloat("tobianoCoverage")
                };
                int index = Array.FindIndex(TobianoPhenotypes, x => x == phenotype);
                // If not found, fall back to index 0
                index = Math.Max(0, index);

                overlays.Add(Tobiano[index]);
            }
        }
    }
}
