using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Veridian.Perspective.TerrainMerger.Core
{
    [Serializable]
    public struct MergerBounds
    {
        public float XMin;
        public float XMax;
        public float ZMin;
        public float ZMax;

        public float Width => XMax - XMin;
        public float Length => ZMax - ZMin;

        public MergerBounds(float xMin, float xMax, float zMin, float zMax)
        {
            XMin = xMin; XMax = xMax; ZMin = zMin; ZMax = zMax;
        }
    }

    [Serializable]
    public struct MergerConfiguration
    {
        public string TargetTerrainName;
        public MergerBounds Bounds;
        public int TargetBasemapResolution;
        public bool CopySettingsFromFirstTerrain;
        public float BlendRadius;

        public static MergerConfiguration Default(MergerBounds bounds) => new MergerConfiguration
        {
            TargetTerrainName = "Merged_Master_Terrain",
            Bounds = bounds,
            TargetBasemapResolution = 1024,
            CopySettingsFromFirstTerrain = true,
            BlendRadius = 15f
        };
    }

    public class MergerResult
    {
        public bool Success;
        public string ErrorMessage;
        public Terrain MergedTerrain;
        public TerrainData MergedTerrainData;
        public TimeSpan ExecutionTime;

        // Decoupled Payload Container
        public float[,,] GeneratedAlphamaps;
    }

    namespace Internal
    {
        internal struct SourceTerrainInfo
        {
            public float WorldX, WorldZ, WorldMinY;
            public float SizeX, SizeZ, SizeY;

            public int HeightOffset, HeightRes;
            public int AlphaOffset, AlphaRes, NumAlphaLayers, AlphaLayerMapOffset;
            public int DetailOffset, DetailRes, NumDetailLayers, DetailLayerMapOffset;
            public int HolesOffset, HolesRes;
            public int TreeOffset, NumTrees, TreeMapOffset;
        }

        internal struct SourceTreeData
        {
            public int TerrainIndex;
            public TreeInstance Tree;
        }

        internal struct MergerCache : IDisposable
        {
            public NativeArray<SourceTerrainInfo> Infos;
            public NativeArray<float> AllHeights;
            public NativeArray<float> AllAlphas;
            public NativeArray<int> AllDetails;
            public NativeArray<bool> AllHoles;
            public NativeArray<SourceTreeData> AllTrees;

            public NativeArray<int> AlphaLayerMaps;
            public NativeArray<int> DetailLayerMaps;
            public NativeArray<int> TreeMaps;

            public NativeArray<float> TargetHeights;
            public NativeArray<int> WinnerMap;
            public NativeArray<float> TargetAlphas;
            public NativeArray<int> TargetDetails;
            public NativeArray<bool> TargetHoles;
            public NativeList<TreeInstance> TargetTrees;

            public void Dispose()
            {
                if (Infos.IsCreated) Infos.Dispose();
                if (AllHeights.IsCreated) AllHeights.Dispose();
                if (AllAlphas.IsCreated) AllAlphas.Dispose();
                if (AllDetails.IsCreated) AllDetails.Dispose();
                if (AllHoles.IsCreated) AllHoles.Dispose();
                if (AllTrees.IsCreated) AllTrees.Dispose();

                if (AlphaLayerMaps.IsCreated) AlphaLayerMaps.Dispose();
                if (DetailLayerMaps.IsCreated) DetailLayerMaps.Dispose();
                if (TreeMaps.IsCreated) TreeMaps.Dispose();

                if (TargetHeights.IsCreated) TargetHeights.Dispose();
                if (WinnerMap.IsCreated) WinnerMap.Dispose();
                if (TargetAlphas.IsCreated) TargetAlphas.Dispose();
                if (TargetDetails.IsCreated) TargetDetails.Dispose();
                if (TargetHoles.IsCreated) TargetHoles.Dispose();
                if (TargetTrees.IsCreated) TargetTrees.Dispose();
            }
        }
    }

    namespace Jobs
    {
        using Internal;

        [BurstCompile(CompileSynchronously = false, FloatPrecision = FloatPrecision.Standard, FloatMode = FloatMode.Fast)]
        internal struct MergeHeightmapJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<SourceTerrainInfo> SourceTerrains;
            [ReadOnly] public NativeArray<float> AllHeights;

            [WriteOnly] public NativeArray<float> TargetHeights;
            [WriteOnly] public NativeArray<int> WinnerMap;

            public int TargetRes;
            public float TargetMinX, TargetMinZ;
            public float TargetSizeX, TargetSizeZ;
            public float TargetMinY, TargetSizeY;
            public float BlendRadius;

            private struct Overlap
            {
                public int TerrainIndex;
                public float Y;
                public float Weight;
                public float DistToEdge;
            }

            public void Execute(int index)
            {
                int tz = index / TargetRes;
                int tx = index % TargetRes;

                float u = (float)tx / (TargetRes - 1);
                float v = (float)tz / (TargetRes - 1);

                float worldX = TargetMinX + u * TargetSizeX;
                float worldZ = TargetMinZ + v * TargetSizeZ;

                const float eps = 0.001f;
                // Burst natively maps Allocator.Temp to an extremely fast thread-local stack stack. 
                // UninitializedMemory eliminates the C++ zero-wiping overhead loop on this array.
                var overlaps = new NativeArray<Overlap>(64, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                int overlapCount = 0;

                for (int i = 0; i < SourceTerrains.Length; i++)
                {
                    var info = SourceTerrains[i];

                    if (worldX >= info.WorldX - eps && worldX <= info.WorldX + info.SizeX + eps &&
                        worldZ >= info.WorldZ - eps && worldZ <= info.WorldZ + info.SizeZ + eps)
                    {
                        float su = (worldX - info.WorldX) / info.SizeX;
                        float sv = (worldZ - info.WorldZ) / info.SizeZ;

                        float sampledH = SampleBilinear(AllHeights, info.HeightOffset, info.HeightRes, su, sv);
                        float worldY = info.WorldMinY + sampledH * info.SizeY;

                        float dx = math.min(worldX - info.WorldX, (info.WorldX + info.SizeX) - worldX);
                        float dz = math.min(worldZ - info.WorldZ, (info.WorldZ + info.SizeZ) - worldZ);
                        float distToEdge = math.max(0f, math.min(dx, dz));

                        float weight = BlendRadius > 0.001f ? math.saturate(distToEdge / BlendRadius) : 1.0f;
                        weight = weight * weight * (3f - 2f * weight);

                        if (overlapCount < 64)
                        {
                            overlaps[overlapCount++] = new Overlap { TerrainIndex = i, Y = worldY, Weight = weight, DistToEdge = distToEdge };
                        }
                    }
                }

                if (overlapCount > 0)
                {
                    float maxDist = 0f;
                    for (int i = 0; i < overlapCount; i++) maxDist = math.max(maxDist, overlaps[i].DistToEdge);

                    if (overlapCount == 1 || maxDist <= 0.1f)
                    {
                        for (int i = 0; i < overlapCount; i++)
                        {
                            var temp = overlaps[i];
                            temp.Weight = 1.0f;
                            overlaps[i] = temp;
                        }
                    }
                }

                for (int i = 0; i < overlapCount - 1; i++)
                {
                    for (int j = i + 1; j < overlapCount; j++)
                    {
                        if (overlaps[j].Y > overlaps[i].Y)
                        {
                            var temp = overlaps[i];
                            overlaps[i] = overlaps[j];
                            overlaps[j] = temp;
                        }
                    }
                }

                float finalY = TargetMinY;
                int dominantTerrain = -1;

                if (overlapCount > 0)
                {
                    finalY = 0f;
                    float alphaLeft = 1.0f;
                    float maxEffectiveWeight = -1f;

                    for (int i = 0; i < overlapCount; i++)
                    {
                        float effectiveWeight = overlaps[i].Weight * alphaLeft;
                        finalY += overlaps[i].Y * effectiveWeight;
                        alphaLeft *= (1.0f - overlaps[i].Weight);

                        if (effectiveWeight > maxEffectiveWeight)
                        {
                            maxEffectiveWeight = effectiveWeight;
                            dominantTerrain = overlaps[i].TerrainIndex;
                        }

                        if (alphaLeft <= 0.0001f) break;
                    }

                    float totalAlpha = 1.0f - alphaLeft;
                    if (totalAlpha > 0.0001f)
                    {
                        finalY /= totalAlpha;
                    }
                    else
                    {
                        finalY = overlaps[0].Y;
                        dominantTerrain = overlaps[0].TerrainIndex;
                    }
                }

                WinnerMap[index] = dominantTerrain;
                TargetHeights[index] = math.clamp((finalY - TargetMinY) / TargetSizeY, 0f, 1f);

                overlaps.Dispose();
            }

            private float SampleBilinear(NativeArray<float> data, int offset, int res, float u, float v)
            {
                float x = u * (res - 1);
                float y = v * (res - 1);

                int x0 = (int)math.floor(x);
                int y0 = (int)math.floor(y);

                int x1 = math.clamp(x0 + 1, 0, res - 1);
                int y1 = math.clamp(y0 + 1, 0, res - 1);
                x0 = math.clamp(x0, 0, res - 1);
                y0 = math.clamp(y0, 0, res - 1);

                float tx = x - x0;
                float ty = y - y0;

                float h00 = data[offset + y0 * res + x0];
                float h10 = data[offset + y0 * res + x1];
                float h01 = data[offset + y1 * res + x0];
                float h11 = data[offset + y1 * res + x1];

                return math.lerp(math.lerp(h00, h10, tx), math.lerp(h01, h11, tx), ty);
            }
        }

        [BurstCompile(CompileSynchronously = false, FloatPrecision = FloatPrecision.Standard, FloatMode = FloatMode.Fast)]
        internal struct MergeAlphamapsJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<SourceTerrainInfo> SourceTerrains;
            [ReadOnly] public NativeArray<float> AllHeights;
            [ReadOnly] public NativeArray<float> AllAlphamaps;
            [ReadOnly] public NativeArray<int> AlphaLayerMaps;
            [ReadOnly] public NativeArray<int> WinnerMap;

            public int TargetRes;
            public int TargetHeightRes;
            public int NumGlobalLayers;
            public float TargetMinX, TargetMinZ;
            public float TargetSizeX, TargetSizeZ;
            public float BlendRadius;

            [NativeDisableParallelForRestriction]
            public NativeArray<float> TargetAlphamaps;

            private struct Overlap
            {
                public int TerrainIndex;
                public float Y;
                public float Weight;
                public float DistToEdge;
            }

            public void Execute(int index)
            {
                int tz = index / TargetRes;
                int tx = index % TargetRes;

                float u = ((float)tx + 0.5f) / TargetRes;
                float v = ((float)tz + 0.5f) / TargetRes;

                float worldX = TargetMinX + u * TargetSizeX;
                float worldZ = TargetMinZ + v * TargetSizeZ;

                int baseIdx = (tz * TargetRes * NumGlobalLayers) + (tx * NumGlobalLayers);
                for (int l = 0; l < NumGlobalLayers; l++) TargetAlphamaps[baseIdx + l] = 0f;

                if (NumGlobalLayers == 0) return;

                const float eps = 0.001f;
                var overlaps = new NativeArray<Overlap>(64, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                int overlapCount = 0;

                for (int i = 0; i < SourceTerrains.Length; i++)
                {
                    var info = SourceTerrains[i];

                    if (worldX >= info.WorldX - eps && worldX <= info.WorldX + info.SizeX + eps &&
                        worldZ >= info.WorldZ - eps && worldZ <= info.WorldZ + info.SizeZ + eps)
                    {
                        float su = (worldX - info.WorldX) / info.SizeX;
                        float sv = (worldZ - info.WorldZ) / info.SizeZ;

                        float sampledH = SampleBilinear(AllHeights, info.HeightOffset, info.HeightRes, su, sv);
                        float worldY = info.WorldMinY + sampledH * info.SizeY;

                        float dx = math.min(worldX - info.WorldX, (info.WorldX + info.SizeX) - worldX);
                        float dz = math.min(worldZ - info.WorldZ, (info.WorldZ + info.SizeZ) - worldZ);
                        float distToEdge = math.max(0f, math.min(dx, dz));

                        float weight = BlendRadius > 0.001f ? math.saturate(distToEdge / BlendRadius) : 1.0f;
                        weight = weight * weight * (3f - 2f * weight);

                        if (overlapCount < 64)
                        {
                            overlaps[overlapCount++] = new Overlap { TerrainIndex = i, Y = worldY, Weight = weight, DistToEdge = distToEdge };
                        }
                    }
                }

                if (overlapCount > 0)
                {
                    float maxDist = 0f;
                    for (int i = 0; i < overlapCount; i++) maxDist = math.max(maxDist, overlaps[i].DistToEdge);

                    if (overlapCount == 1 || maxDist <= 0.1f)
                    {
                        for (int i = 0; i < overlapCount; i++)
                        {
                            var temp = overlaps[i];
                            temp.Weight = 1.0f;
                            overlaps[i] = temp;
                        }
                    }
                }

                for (int i = 0; i < overlapCount - 1; i++)
                {
                    for (int j = i + 1; j < overlapCount; j++)
                    {
                        if (overlaps[j].Y > overlaps[i].Y)
                        {
                            var temp = overlaps[i];
                            overlaps[i] = overlaps[j];
                            overlaps[j] = temp;
                        }
                    }
                }

                float alphaLeft = 1.0f;

                for (int i = 0; i < overlapCount; i++)
                {
                    float effectiveWeight = overlaps[i].Weight * alphaLeft;
                    alphaLeft *= (1.0f - overlaps[i].Weight);

                    if (effectiveWeight > 0.0001f)
                    {
                        var info = SourceTerrains[overlaps[i].TerrainIndex];
                        if (info.NumAlphaLayers > 0)
                        {
                            float su = (worldX - info.WorldX) / info.SizeX;
                            float sv = (worldZ - info.WorldZ) / info.SizeZ;

                            float sx = su * info.AlphaRes - 0.5f;
                            float sy = sv * info.AlphaRes - 0.5f;

                            int x0 = (int)math.floor(sx);
                            int y0 = (int)math.floor(sy);
                            int x1 = x0 + 1;
                            int y1 = y0 + 1;

                            int cx0 = math.clamp(x0, 0, info.AlphaRes - 1);
                            int cy0 = math.clamp(y0, 0, info.AlphaRes - 1);
                            int cx1 = math.clamp(x1, 0, info.AlphaRes - 1);
                            int cy1 = math.clamp(y1, 0, info.AlphaRes - 1);

                            float txFactor = sx - x0;
                            float tyFactor = sy - y0;

                            for (int l = 0; l < info.NumAlphaLayers; l++)
                            {
                                int offset = info.AlphaOffset;
                                int res = info.AlphaRes;
                                int numL = info.NumAlphaLayers;

                                float a00 = AllAlphamaps[offset + (cy0 * res * numL) + (cx0 * numL) + l];
                                float a10 = AllAlphamaps[offset + (cy0 * res * numL) + (cx1 * numL) + l];
                                float a01 = AllAlphamaps[offset + (cy1 * res * numL) + (cx0 * numL) + l];
                                float a11 = AllAlphamaps[offset + (cy1 * res * numL) + (cx1 * numL) + l];

                                float ax0 = math.lerp(a00, a10, txFactor);
                                float ax1 = math.lerp(a01, a11, txFactor);
                                float val = math.max(0f, math.lerp(ax0, ax1, tyFactor));

                                int masterLayer = AlphaLayerMaps[info.AlphaLayerMapOffset + l];
                                TargetAlphamaps[baseIdx + masterLayer] += val * effectiveWeight;
                            }
                        }
                    }
                    if (alphaLeft <= 0.0001f) break;
                }

                float realTotalAlphaSum = 0f;
                for (int l = 0; l < NumGlobalLayers; l++) realTotalAlphaSum += TargetAlphamaps[baseIdx + l];

                if (realTotalAlphaSum > 0.0001f)
                {
                    float invTotal = 1.0f / realTotalAlphaSum;
                    for (int l = 0; l < NumGlobalLayers; l++) TargetAlphamaps[baseIdx + l] *= invTotal;
                }
                else
                {
                    int hx = (int)math.clamp(math.round(u * (TargetHeightRes - 1)), 0, TargetHeightRes - 1);
                    int hz = (int)math.clamp(math.round(v * (TargetHeightRes - 1)), 0, TargetHeightRes - 1);

                    int winner = WinnerMap[hz * TargetHeightRes + hx];
                    if (winner != -1)
                    {
                        var info = SourceTerrains[winner];
                        if (info.NumAlphaLayers > 0)
                        {
                            for (int l = 0; l < NumGlobalLayers; l++) TargetAlphamaps[baseIdx + l] = 0f;

                            float su = (worldX - info.WorldX) / info.SizeX;
                            float sv = (worldZ - info.WorldZ) / info.SizeZ;

                            float sx = su * info.AlphaRes - 0.5f;
                            float sy = sv * info.AlphaRes - 0.5f;

                            int x0 = (int)math.floor(sx);
                            int y0 = (int)math.floor(sy);
                            int x1 = x0 + 1;
                            int y1 = y0 + 1;

                            int cx0 = math.clamp(x0, 0, info.AlphaRes - 1);
                            int cy0 = math.clamp(y0, 0, info.AlphaRes - 1);
                            int cx1 = math.clamp(x1, 0, info.AlphaRes - 1);
                            int cy1 = math.clamp(y1, 0, info.AlphaRes - 1);

                            float txFactor = sx - x0;
                            float tyFactor = sy - y0;
                            float totalWeight = 0f;

                            for (int l = 0; l < info.NumAlphaLayers; l++)
                            {
                                int offset = info.AlphaOffset;
                                int res = info.AlphaRes;
                                int numL = info.NumAlphaLayers;

                                float a00 = AllAlphamaps[offset + (cy0 * res * numL) + (cx0 * numL) + l];
                                float a10 = AllAlphamaps[offset + (cy0 * res * numL) + (cx1 * numL) + l];
                                float a01 = AllAlphamaps[offset + (cy1 * res * numL) + (cx0 * numL) + l];
                                float a11 = AllAlphamaps[offset + (cy1 * res * numL) + (cx1 * numL) + l];

                                float ax0 = math.lerp(a00, a10, txFactor);
                                float ax1 = math.lerp(a01, a11, txFactor);
                                float val = math.max(0f, math.lerp(ax0, ax1, tyFactor));

                                int masterLayer = AlphaLayerMaps[info.AlphaLayerMapOffset + l];
                                TargetAlphamaps[baseIdx + masterLayer] += val;
                                totalWeight += val;
                            }
                            if (totalWeight > 0.0001f)
                            {
                                float inv = 1.0f / totalWeight;
                                for (int l = 0; l < NumGlobalLayers; l++) TargetAlphamaps[baseIdx + l] *= inv;
                            }
                        }
                        else TargetAlphamaps[baseIdx] = 1f;
                    }
                    else if (NumGlobalLayers > 0) TargetAlphamaps[baseIdx] = 1f;
                }

                overlaps.Dispose();
            }

            private float SampleBilinear(NativeArray<float> data, int offset, int res, float u, float v)
            {
                float x = u * (res - 1);
                float y = v * (res - 1);

                int x0 = (int)math.floor(x);
                int y0 = (int)math.floor(y);

                int x1 = math.clamp(x0 + 1, 0, res - 1);
                int y1 = math.clamp(y0 + 1, 0, res - 1);
                x0 = math.clamp(x0, 0, res - 1);
                y0 = math.clamp(y0, 0, res - 1);

                float tx = x - x0;
                float ty = y - y0;

                float h00 = data[offset + y0 * res + x0];
                float h10 = data[offset + y0 * res + x1];
                float h01 = data[offset + y1 * res + x0];
                float h11 = data[offset + y1 * res + x1];

                return math.lerp(math.lerp(h00, h10, tx), math.lerp(h01, h11, tx), ty);
            }
        }

        [BurstCompile(CompileSynchronously = false, FloatPrecision = FloatPrecision.Standard, FloatMode = FloatMode.Fast)]
        internal struct MergeDetailsJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<SourceTerrainInfo> SourceTerrains;
            [ReadOnly] public NativeArray<float> AllHeights;
            [ReadOnly] public NativeArray<int> AllDetails;
            [ReadOnly] public NativeArray<int> DetailLayerMaps;
            [ReadOnly] public NativeArray<int> WinnerMap;

            public int TargetRes;
            public int TargetHeightRes;
            public int NumGlobalDetails;
            public float TargetMinX, TargetMinZ;
            public float TargetSizeX, TargetSizeZ;
            public float BlendRadius;

            [NativeDisableParallelForRestriction]
            public NativeArray<int> TargetDetails;

            private struct Overlap
            {
                public int TerrainIndex;
                public float Y;
                public float Weight;
                public float DistToEdge;
            }

            public void Execute(int index)
            {
                int tz = index / TargetRes;
                int tx = index % TargetRes;

                float u = ((float)tx + 0.5f) / TargetRes;
                float v = ((float)tz + 0.5f) / TargetRes;

                float worldX = TargetMinX + u * TargetSizeX;
                float worldZ = TargetMinZ + v * TargetSizeZ;

                int baseIdx = (tz * TargetRes * NumGlobalDetails) + (tx * NumGlobalDetails);
                for (int l = 0; l < NumGlobalDetails; l++) TargetDetails[baseIdx + l] = 0;

                if (NumGlobalDetails == 0) return;

                const float eps = 0.001f;
                var overlaps = new NativeArray<Overlap>(64, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                var tempDetails = new NativeArray<float>(NumGlobalDetails, Allocator.Temp); // Auto-zeroed natively

                int overlapCount = 0;

                for (int i = 0; i < SourceTerrains.Length; i++)
                {
                    var info = SourceTerrains[i];

                    if (worldX >= info.WorldX - eps && worldX <= info.WorldX + info.SizeX + eps &&
                        worldZ >= info.WorldZ - eps && worldZ <= info.WorldZ + info.SizeZ + eps)
                    {
                        float su = (worldX - info.WorldX) / info.SizeX;
                        float sv = (worldZ - info.WorldZ) / info.SizeZ;

                        float sampledH = SampleBilinear(AllHeights, info.HeightOffset, info.HeightRes, su, sv);
                        float worldY = info.WorldMinY + sampledH * info.SizeY;

                        float dx = math.min(worldX - info.WorldX, (info.WorldX + info.SizeX) - worldX);
                        float dz = math.min(worldZ - info.WorldZ, (info.WorldZ + info.SizeZ) - worldZ);
                        float distToEdge = math.max(0f, math.min(dx, dz));

                        float weight = BlendRadius > 0.001f ? math.saturate(distToEdge / BlendRadius) : 1.0f;
                        weight = weight * weight * (3f - 2f * weight);

                        if (overlapCount < 64)
                        {
                            overlaps[overlapCount++] = new Overlap { TerrainIndex = i, Y = worldY, Weight = weight, DistToEdge = distToEdge };
                        }
                    }
                }

                if (overlapCount > 0)
                {
                    float maxDist = 0f;
                    for (int i = 0; i < overlapCount; i++) maxDist = math.max(maxDist, overlaps[i].DistToEdge);

                    if (overlapCount == 1 || maxDist <= 0.1f)
                    {
                        for (int i = 0; i < overlapCount; i++)
                        {
                            var temp = overlaps[i];
                            temp.Weight = 1.0f;
                            overlaps[i] = temp;
                        }
                    }
                }

                for (int i = 0; i < overlapCount - 1; i++)
                {
                    for (int j = i + 1; j < overlapCount; j++)
                    {
                        if (overlaps[j].Y > overlaps[i].Y)
                        {
                            var temp = overlaps[i];
                            overlaps[i] = overlaps[j];
                            overlaps[j] = temp;
                        }
                    }
                }

                float alphaLeft = 1.0f;
                float totalAlpha = 0f;

                for (int i = 0; i < overlapCount; i++)
                {
                    float a = overlaps[i].Weight * alphaLeft;
                    alphaLeft *= (1.0f - overlaps[i].Weight);
                    totalAlpha += a;

                    if (a > 0.001f)
                    {
                        var info = SourceTerrains[overlaps[i].TerrainIndex];
                        if (info.NumDetailLayers > 0)
                        {
                            float su = (worldX - info.WorldX) / info.SizeX;
                            float sv = (worldZ - info.WorldZ) / info.SizeZ;

                            int sx = math.clamp((int)math.floor(su * info.DetailRes), 0, info.DetailRes - 1);
                            int sz = math.clamp((int)math.floor(sv * info.DetailRes), 0, info.DetailRes - 1);

                            for (int l = 0; l < info.NumDetailLayers; l++)
                            {
                                int val = AllDetails[info.DetailOffset + (sz * info.DetailRes * info.NumDetailLayers) + (sx * info.NumDetailLayers) + l];
                                int masterLayer = DetailLayerMaps[info.DetailLayerMapOffset + l];
                                tempDetails[masterLayer] += val * a;
                            }
                        }
                    }
                    if (alphaLeft <= 0.0001f) break;
                }

                if (totalAlpha > 0.0001f)
                {
                    float invTotal = 1.0f / totalAlpha;
                    for (int l = 0; l < NumGlobalDetails; l++)
                    {
                        TargetDetails[baseIdx + l] = (int)math.round(tempDetails[l] * invTotal);
                    }
                }
                else
                {
                    int hx = (int)math.clamp(math.round(u * (TargetHeightRes - 1)), 0, TargetHeightRes - 1);
                    int hz = (int)math.clamp(math.round(v * (TargetHeightRes - 1)), 0, TargetHeightRes - 1);

                    int winner = WinnerMap[hz * TargetHeightRes + hx];
                    if (winner != -1)
                    {
                        var info = SourceTerrains[winner];
                        if (info.NumDetailLayers > 0)
                        {
                            float su = (worldX - info.WorldX) / info.SizeX;
                            float sv = (worldZ - info.WorldZ) / info.SizeZ;

                            int sx = math.clamp((int)math.floor(su * info.DetailRes), 0, info.DetailRes - 1);
                            int sz = math.clamp((int)math.floor(sv * info.DetailRes), 0, info.DetailRes - 1);

                            for (int l = 0; l < info.NumDetailLayers; l++)
                            {
                                int val = AllDetails[info.DetailOffset + (sz * info.DetailRes * info.NumDetailLayers) + (sx * info.NumDetailLayers) + l];
                                int masterLayer = DetailLayerMaps[info.DetailLayerMapOffset + l];
                                TargetDetails[baseIdx + masterLayer] += val;
                            }
                        }
                    }
                }

                overlaps.Dispose();
                tempDetails.Dispose();
            }

            private float SampleBilinear(NativeArray<float> data, int offset, int res, float u, float v)
            {
                float x = u * (res - 1);
                float y = v * (res - 1);

                int x0 = (int)math.floor(x);
                int y0 = (int)math.floor(y);

                int x1 = math.clamp(x0 + 1, 0, res - 1);
                int y1 = math.clamp(y0 + 1, 0, res - 1);
                x0 = math.clamp(x0, 0, res - 1);
                y0 = math.clamp(y0, 0, res - 1);

                float tx = x - x0;
                float ty = y - y0;

                float h00 = data[offset + y0 * res + x0];
                float h10 = data[offset + y0 * res + x1];
                float h01 = data[offset + y1 * res + x0];
                float h11 = data[offset + y1 * res + x1];

                return math.lerp(math.lerp(h00, h10, tx), math.lerp(h01, h11, tx), ty);
            }
        }

        [BurstCompile(CompileSynchronously = false, FloatPrecision = FloatPrecision.Standard, FloatMode = FloatMode.Fast)]
        internal struct MergeHolesJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<SourceTerrainInfo> SourceTerrains;
            [ReadOnly] public NativeArray<float> AllHeights;
            [ReadOnly] public NativeArray<bool> AllHoles;
            [ReadOnly] public NativeArray<int> WinnerMap;

            [WriteOnly] public NativeArray<bool> TargetHoles;

            public int TargetRes;
            public int TargetHeightRes;
            public float TargetMinX, TargetMinZ;
            public float TargetSizeX, TargetSizeZ;

            public void Execute(int index)
            {
                int tz = index / TargetRes;
                int tx = index % TargetRes;

                float u = ((float)tx + 0.5f) / TargetRes;
                float v = ((float)tz + 0.5f) / TargetRes;

                float worldX = TargetMinX + u * TargetSizeX;
                float worldZ = TargetMinZ + v * TargetSizeZ;

                int hx = (int)math.clamp(math.round(u * (TargetHeightRes - 1)), 0, TargetHeightRes - 1);
                int hz = (int)math.clamp(math.round(v * (TargetHeightRes - 1)), 0, TargetHeightRes - 1);

                int winner = WinnerMap[hz * TargetHeightRes + hx];

                if (winner != -1)
                {
                    var info = SourceTerrains[winner];
                    if (info.HolesRes > 0)
                    {
                        float su = (worldX - info.WorldX) / info.SizeX;
                        float sv = (worldZ - info.WorldZ) / info.SizeZ;

                        int sx = math.clamp((int)math.floor(su * info.HolesRes), 0, info.HolesRes - 1);
                        int sz = math.clamp((int)math.floor(sv * info.HolesRes), 0, info.HolesRes - 1);

                        TargetHoles[index] = AllHoles[info.HolesOffset + sz * info.HolesRes + sx];
                    }
                    else TargetHoles[index] = true;
                }
                else TargetHoles[index] = true;
            }
        }

        [BurstCompile(CompileSynchronously = false, FloatPrecision = FloatPrecision.Standard, FloatMode = FloatMode.Fast)]
        internal struct FilterTreesJob : IJob
        {
            [ReadOnly] public NativeArray<SourceTreeData> SourceTrees;
            [ReadOnly] public NativeArray<SourceTerrainInfo> SourceTerrains;
            [ReadOnly] public NativeArray<int> TreeMaps;
            [ReadOnly] public NativeArray<float> MasterHeights;
            [ReadOnly] public NativeArray<int> WinnerMap;

            public int MasterHeightRes;
            public float TargetMinX, TargetMinZ;
            public float TargetSizeX, TargetSizeZ;
            public float TargetMinY, TargetSizeY;

            public NativeList<TreeInstance> TargetTrees;

            public void Execute()
            {
                for (int i = 0; i < SourceTrees.Length; i++)
                {
                    var srcTree = SourceTrees[i];
                    var info = SourceTerrains[srcTree.TerrainIndex];
                    var tree = srcTree.Tree;

                    float worldX = info.WorldX + tree.position.x * info.SizeX;
                    float worldZ = info.WorldZ + tree.position.z * info.SizeZ;

                    if (worldX >= TargetMinX && worldX <= TargetMinX + TargetSizeX &&
                        worldZ >= TargetMinZ && worldZ <= TargetMinZ + TargetSizeZ)
                    {
                        float u = (worldX - TargetMinX) / TargetSizeX;
                        float v = (worldZ - TargetMinZ) / TargetSizeZ;

                        int hx = (int)math.clamp(math.round(u * (MasterHeightRes - 1)), 0, MasterHeightRes - 1);
                        int hz = (int)math.clamp(math.round(v * (MasterHeightRes - 1)), 0, MasterHeightRes - 1);

                        int winner = WinnerMap[hz * MasterHeightRes + hx];

                        if (winner == srcTree.TerrainIndex)
                        {
                            float masterH = SampleBilinear(MasterHeights, MasterHeightRes, u, v);
                            float masterWorldY = TargetMinY + masterH * TargetSizeY;

                            TreeInstance newTree = tree;
                            newTree.position = new Vector3(u, (masterWorldY - TargetMinY) / TargetSizeY, v);
                            newTree.prototypeIndex = TreeMaps[info.TreeMapOffset + tree.prototypeIndex];
                            TargetTrees.Add(newTree);
                        }
                    }
                }
            }

            private float SampleBilinear(NativeArray<float> data, int res, float u, float v)
            {
                float x = u * (res - 1);
                float y = v * (res - 1);

                int x0 = (int)math.floor(x);
                int y0 = (int)math.floor(y);
                int x1 = math.clamp(x0 + 1, 0, res - 1);
                int y1 = math.clamp(y0 + 1, 0, res - 1);
                x0 = math.clamp(x0, 0, res - 1);
                y0 = math.clamp(y0, 0, res - 1);

                float tx = x - x0;
                float ty = y - y0;

                float h00 = data[y0 * res + x0];
                float h10 = data[y0 * res + x1];
                float h01 = data[y1 * res + x0];
                float h11 = data[y1 * res + x1];

                return math.lerp(math.lerp(h00, h10, tx), math.lerp(h01, h11, tx), ty);
            }
        }
    }

    public static class TerrainMergerEngine
    {
        private static bool _isProcessing = false;
        public static bool IsProcessing => _isProcessing;

        private const int MAX_HEIGHTMAP_RES = 4097;
        private const int MAX_ALPHAMAP_RES = 4096;
        private const int MAX_DETAIL_RES = 4096;

        // ARCHITECTURE FIX: Converted `async void` to `async Task` to structurally prevent 
        // unhandled exceptions bypassing standard error flows and cleanly handle state logic.
        public static async Task MergeTerrainsAsync(List<Terrain> sourceTerrains, MergerConfiguration config, Action<MergerResult> onComplete, Action<float> onProgress, CancellationToken cancelToken = default)
        {
            if (_isProcessing)
            {
                onComplete?.Invoke(new MergerResult { Success = false, ErrorMessage = "Merger Engine is currently occupied." });
                return;
            }

            // ARCHITECTURE FIX: Snapshot list internally. The original script executed `sourceTerrains.RemoveAll()` 
            // inside the engine logic, which unintentionally mutated the caller's input array permanently!
            var validTerrains = sourceTerrains?.Where(t => t != null && t.terrainData != null).ToList();

            if (validTerrains == null || validTerrains.Count == 0)
            {
                onComplete?.Invoke(new MergerResult { Success = false, ErrorMessage = "No valid input terrains provided." });
                return;
            }

            _isProcessing = true;
            Stopwatch sw = Stopwatch.StartNew();
            onProgress?.Invoke(0.01f);

            Internal.MergerCache cache = new Internal.MergerCache();

            // Cascading master handle safely binds job dependencies progressively, guaranteeing all active threads 
            // complete cleanly if exceptions are thrown, eliminating C++ hard crashes from memory-disposal races.
            JobHandle masterJobHandle = default;

            TerrainData finalTd = null;
            Terrain finalTerrain = null;
            bool isSuccess = false;

            try
            {
                float maxDensityH = 0f, maxDensityA = 0f, maxDensityD = 0f;
                float globalMinY = float.MaxValue;
                float globalMaxY = float.MinValue;

                int totalHeights = 0, totalAlphas = 0, totalDetails = 0, totalHoles = 0, totalTrees = 0;
                int totalAlphaMaps = 0, totalDetailMaps = 0, totalTreeMaps = 0;

                foreach (var t in validTerrains)
                {
                    var td = t.terrainData;

                    float maxDim = Mathf.Max(td.size.x, td.size.z);
                    if (maxDim > 0.001f)
                    {
                        maxDensityH = Mathf.Max(maxDensityH, (td.heightmapResolution - 1) / maxDim);
                        if (td.terrainLayers.Length > 0) maxDensityA = Mathf.Max(maxDensityA, td.alphamapResolution / maxDim);
                        if (td.detailPrototypes.Length > 0) maxDensityD = Mathf.Max(maxDensityD, td.detailResolution / maxDim);
                    }

                    globalMinY = Mathf.Min(globalMinY, t.transform.position.y);
                    globalMaxY = Mathf.Max(globalMaxY, t.transform.position.y + td.size.y);

                    totalHeights += td.heightmapResolution * td.heightmapResolution;
                    totalAlphas += td.alphamapResolution * td.alphamapResolution * td.terrainLayers.Length;
                    totalDetails += td.detailResolution * td.detailResolution * td.detailPrototypes.Length;
                    if (td.holesResolution > 0) totalHoles += td.holesResolution * td.holesResolution;
                    totalTrees += td.treeInstanceCount;

                    totalAlphaMaps += td.terrainLayers.Length;
                    totalDetailMaps += td.detailPrototypes.Length;
                    totalTreeMaps += td.treePrototypes.Length;
                }

                // ARCHITECTURE FIX: Fail gracefully if absolutely no height data could be mathematically gathered,
                // stopping Burst from failing during 0-length unmanaged array initialization.
                if (totalHeights == 0)
                {
                    onComplete?.Invoke(new MergerResult { Success = false, ErrorMessage = "No valid terrain heights found to process." });
                    return;
                }

                float targetSizeY = Mathf.Max(globalMaxY - globalMinY, 0.1f);
                float maxBoundsDim = Mathf.Max(config.Bounds.Width, config.Bounds.Length);

                int targetHeightRes = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.CeilToInt(maxDensityH * maxBoundsDim)) + 1, 33, MAX_HEIGHTMAP_RES);
                int targetAlphaRes = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.CeilToInt(maxDensityA * maxBoundsDim)), 16, MAX_ALPHAMAP_RES);
                int targetDetailRes = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.CeilToInt(maxDensityD * maxBoundsDim)), 16, MAX_DETAIL_RES);
                int targetHolesRes = targetHeightRes - 1;

                cache.Infos = new NativeArray<Internal.SourceTerrainInfo>(validTerrains.Count, Allocator.Persistent);
                if (totalHeights > 0) cache.AllHeights = new NativeArray<float>(totalHeights, Allocator.Persistent);
                if (totalAlphas > 0) cache.AllAlphas = new NativeArray<float>(totalAlphas, Allocator.Persistent);
                if (totalDetails > 0) cache.AllDetails = new NativeArray<int>(totalDetails, Allocator.Persistent);
                if (totalHoles > 0) cache.AllHoles = new NativeArray<bool>(totalHoles, Allocator.Persistent);
                if (totalTrees > 0) cache.AllTrees = new NativeArray<Internal.SourceTreeData>(totalTrees, Allocator.Persistent);

                if (totalAlphaMaps > 0) cache.AlphaLayerMaps = new NativeArray<int>(totalAlphaMaps, Allocator.Persistent);
                if (totalDetailMaps > 0) cache.DetailLayerMaps = new NativeArray<int>(totalDetailMaps, Allocator.Persistent);
                if (totalTreeMaps > 0) cache.TreeMaps = new NativeArray<int>(totalTreeMaps, Allocator.Persistent);

                List<TerrainLayer> masterLayers = new List<TerrainLayer>();
                List<DetailPrototype> masterDetails = new List<DetailPrototype>();
                List<TreePrototype> masterTrees = new List<TreePrototype>();

                int hOff = 0, aOff = 0, dOff = 0, hoOff = 0, tOff = 0;
                int aMapOff = 0, dMapOff = 0, tMapOff = 0;

                for (int i = 0; i < validTerrains.Count; i++)
                {
                    if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();

                    var t = validTerrains[i];
                    var td = t.terrainData;

                    var info = new Internal.SourceTerrainInfo
                    {
                        WorldX = t.transform.position.x,
                        WorldZ = t.transform.position.z,
                        WorldMinY = t.transform.position.y,
                        SizeX = td.size.x,
                        SizeZ = td.size.z,
                        SizeY = td.size.y,

                        HeightOffset = hOff,
                        HeightRes = td.heightmapResolution,
                        AlphaOffset = aOff,
                        AlphaRes = td.alphamapResolution,
                        NumAlphaLayers = td.terrainLayers.Length,
                        AlphaLayerMapOffset = aMapOff,
                        DetailOffset = dOff,
                        DetailRes = td.detailResolution,
                        NumDetailLayers = td.detailPrototypes.Length,
                        DetailLayerMapOffset = dMapOff,
                        HolesOffset = hoOff,
                        HolesRes = td.holesResolution,
                        TreeOffset = tOff,
                        NumTrees = td.treeInstanceCount,
                        TreeMapOffset = tMapOff
                    };

                    float[,] heights2D = td.GetHeights(0, 0, info.HeightRes, info.HeightRes);
                    float[] flatH = new float[info.HeightRes * info.HeightRes];
                    Buffer.BlockCopy(heights2D, 0, flatH, 0, flatH.Length * sizeof(float));
                    cache.AllHeights.GetSubArray(hOff, flatH.Length).CopyFrom(flatH);
                    hOff += flatH.Length;

                    await Task.Yield();
                    if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();

                    if (info.NumAlphaLayers > 0)
                    {
                        for (int l = 0; l < info.NumAlphaLayers; l++)
                        {
                            var layer = td.terrainLayers[l];
                            int mIdx = masterLayers.FindIndex(x => x == layer);
                            if (mIdx == -1) { mIdx = masterLayers.Count; masterLayers.Add(layer); }
                            cache.AlphaLayerMaps[aMapOff++] = mIdx;
                        }

                        float[,,] alphas3D = td.GetAlphamaps(0, 0, info.AlphaRes, info.AlphaRes);
                        float[] flatA = new float[info.AlphaRes * info.AlphaRes * info.NumAlphaLayers];
                        Buffer.BlockCopy(alphas3D, 0, flatA, 0, flatA.Length * sizeof(float));
                        cache.AllAlphas.GetSubArray(aOff, flatA.Length).CopyFrom(flatA);
                        aOff += flatA.Length;

                        await Task.Yield();
                        if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();
                    }

                    if (info.NumDetailLayers > 0)
                    {
                        for (int d = 0; d < info.NumDetailLayers; d++)
                        {
                            var dp = td.detailPrototypes[d];
                            int mIdx = masterDetails.FindIndex(x => x.prototype == dp.prototype && x.prototypeTexture == dp.prototypeTexture);
                            if (mIdx == -1) { mIdx = masterDetails.Count; masterDetails.Add(dp); }
                            cache.DetailLayerMaps[dMapOff++] = mIdx;

                            int[,] det2D = td.GetDetailLayer(0, 0, info.DetailRes, info.DetailRes, d);
                            for (int y = 0; y < info.DetailRes; y++)
                            {
                                for (int x = 0; x < info.DetailRes; x++)
                                {
                                    cache.AllDetails[dOff + y * (info.DetailRes * info.NumDetailLayers) + x * info.NumDetailLayers + d] = det2D[y, x];
                                }
                            }
                        }
                        dOff += info.DetailRes * info.DetailRes * info.NumDetailLayers;

                        await Task.Yield();
                        if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();
                    }

                    if (info.HolesRes > 0)
                    {
                        bool[,] holes2D = td.GetHoles(0, 0, info.HolesRes, info.HolesRes);
                        bool[] flatHo = new bool[info.HolesRes * info.HolesRes];
                        int idx = 0;
                        for (int y = 0; y < info.HolesRes; y++)
                            for (int x = 0; x < info.HolesRes; x++)
                                flatHo[idx++] = holes2D[y, x];
                        cache.AllHoles.GetSubArray(hoOff, flatHo.Length).CopyFrom(flatHo);
                        hoOff += flatHo.Length;

                        await Task.Yield();
                        if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();
                    }

                    if (info.NumTrees > 0)
                    {
                        for (int tp = 0; tp < td.treePrototypes.Length; tp++)
                        {
                            var proto = td.treePrototypes[tp];
                            int mIdx = masterTrees.FindIndex(x => x.prefab == proto.prefab);
                            if (mIdx == -1) { mIdx = masterTrees.Count; masterTrees.Add(proto); }
                            cache.TreeMaps[tMapOff++] = mIdx;
                        }

                        var instances = td.treeInstances;
                        for (int tr = 0; tr < instances.Length; tr++)
                            cache.AllTrees[tOff++] = new Internal.SourceTreeData { TerrainIndex = i, Tree = instances[tr] };
                    }

                    cache.Infos[i] = info;
                }

                cache.TargetHeights = new NativeArray<float>(targetHeightRes * targetHeightRes, Allocator.Persistent);
                cache.WinnerMap = new NativeArray<int>(targetHeightRes * targetHeightRes, Allocator.Persistent);
                cache.TargetAlphas = new NativeArray<float>(targetAlphaRes * targetAlphaRes * Mathf.Max(1, masterLayers.Count), Allocator.Persistent);
                cache.TargetDetails = new NativeArray<int>(targetDetailRes * targetDetailRes * Mathf.Max(1, masterDetails.Count), Allocator.Persistent);
                cache.TargetHoles = new NativeArray<bool>(targetHolesRes * targetHolesRes, Allocator.Persistent);
                cache.TargetTrees = new NativeList<TreeInstance>(totalTrees > 0 ? totalTrees : 1, Allocator.Persistent);

                onProgress?.Invoke(0.3f);

                // Set initial cascading handle
                var heightJob = new Jobs.MergeHeightmapJob
                {
                    SourceTerrains = cache.Infos,
                    AllHeights = cache.AllHeights,
                    TargetHeights = cache.TargetHeights,
                    WinnerMap = cache.WinnerMap,
                    TargetRes = targetHeightRes,
                    TargetMinX = config.Bounds.XMin,
                    TargetMinZ = config.Bounds.ZMin,
                    TargetSizeX = config.Bounds.Width,
                    TargetSizeZ = config.Bounds.Length,
                    TargetMinY = globalMinY,
                    TargetSizeY = targetSizeY,
                    BlendRadius = config.BlendRadius
                };

                var hHandle = heightJob.Schedule(targetHeightRes * targetHeightRes, 64);
                masterJobHandle = hHandle;

                // Architecture Fix: Dependency Combines
                // Rather than risking TempJob native memory limits while awaiting tasks below, 
                // we bundle each parallel fork back into a safely tracked `masterJobHandle`.
                if (masterLayers.Count > 0)
                {
                    var alphaHandle = new Jobs.MergeAlphamapsJob
                    {
                        SourceTerrains = cache.Infos,
                        AllHeights = cache.AllHeights,
                        AllAlphamaps = cache.AllAlphas,
                        AlphaLayerMaps = cache.AlphaLayerMaps,
                        WinnerMap = cache.WinnerMap,
                        TargetRes = targetAlphaRes,
                        TargetHeightRes = targetHeightRes,
                        NumGlobalLayers = masterLayers.Count,
                        TargetMinX = config.Bounds.XMin,
                        TargetMinZ = config.Bounds.ZMin,
                        TargetSizeX = config.Bounds.Width,
                        TargetSizeZ = config.Bounds.Length,
                        TargetAlphamaps = cache.TargetAlphas,
                        BlendRadius = config.BlendRadius
                    }.Schedule(targetAlphaRes * targetAlphaRes, 64, hHandle);

                    masterJobHandle = JobHandle.CombineDependencies(masterJobHandle, alphaHandle);
                }

                if (masterDetails.Count > 0)
                {
                    var detailHandle = new Jobs.MergeDetailsJob
                    {
                        SourceTerrains = cache.Infos,
                        AllHeights = cache.AllHeights,
                        AllDetails = cache.AllDetails,
                        DetailLayerMaps = cache.DetailLayerMaps,
                        WinnerMap = cache.WinnerMap,
                        TargetRes = targetDetailRes,
                        TargetHeightRes = targetHeightRes,
                        NumGlobalDetails = masterDetails.Count,
                        TargetMinX = config.Bounds.XMin,
                        TargetMinZ = config.Bounds.ZMin,
                        TargetSizeX = config.Bounds.Width,
                        TargetSizeZ = config.Bounds.Length,
                        TargetDetails = cache.TargetDetails,
                        BlendRadius = config.BlendRadius
                    }.Schedule(targetDetailRes * targetDetailRes, 64, hHandle);

                    masterJobHandle = JobHandle.CombineDependencies(masterJobHandle, detailHandle);
                }

                var holeHandle = new Jobs.MergeHolesJob
                {
                    SourceTerrains = cache.Infos,
                    AllHeights = cache.AllHeights,
                    AllHoles = cache.AllHoles,
                    WinnerMap = cache.WinnerMap,
                    TargetRes = targetHolesRes,
                    TargetHeightRes = targetHeightRes,
                    TargetMinX = config.Bounds.XMin,
                    TargetMinZ = config.Bounds.ZMin,
                    TargetSizeX = config.Bounds.Width,
                    TargetSizeZ = config.Bounds.Length,
                    TargetHoles = cache.TargetHoles
                }.Schedule(targetHolesRes * targetHolesRes, 64, hHandle);

                masterJobHandle = JobHandle.CombineDependencies(masterJobHandle, holeHandle);

                if (totalTrees > 0)
                {
                    var treeHandle = new Jobs.FilterTreesJob
                    {
                        SourceTrees = cache.AllTrees,
                        SourceTerrains = cache.Infos,
                        TreeMaps = cache.TreeMaps,
                        WinnerMap = cache.WinnerMap,
                        MasterHeights = cache.TargetHeights,
                        MasterHeightRes = targetHeightRes,
                        TargetMinX = config.Bounds.XMin,
                        TargetMinZ = config.Bounds.ZMin,
                        TargetSizeX = config.Bounds.Width,
                        TargetSizeZ = config.Bounds.Length,
                        TargetMinY = globalMinY,
                        TargetSizeY = targetSizeY,
                        TargetTrees = cache.TargetTrees
                    }.Schedule(hHandle);

                    masterJobHandle = JobHandle.CombineDependencies(masterJobHandle, treeHandle);
                }

                while (!masterJobHandle.IsCompleted)
                {
                    // By intentionally NOT breaking early on cancellation, we allow the Burst jobs to gracefully conclude natively.
                    // Escaping this loop early would immediately run the `finally` block, disposing Native Arrays 
                    // out from underneath running worker threads and fatally crashing the Unity Editor C++ core.
                    await Task.Yield();
                }

                if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();
                onProgress?.Invoke(0.85f);

                finalTd = new TerrainData();
                finalTd.name = string.IsNullOrWhiteSpace(config.TargetTerrainName) ? "Merged_Master_Terrain" : config.TargetTerrainName;

                TerrainData firstSrcData = validTerrains.FirstOrDefault()?.terrainData;

                // 1. Commit Global Resolutions
                finalTd.heightmapResolution = targetHeightRes;
                finalTd.alphamapResolution = targetAlphaRes;
                finalTd.baseMapResolution = config.TargetBasemapResolution;

                if (firstSrcData != null)
                {
                    finalTd.SetDetailResolution(targetDetailRes, firstSrcData.detailResolutionPerPatch);
                    finalTd.SetDetailScatterMode(firstSrcData.detailScatterMode);
                }
                else
                {
                    finalTd.SetDetailResolution(targetDetailRes, 32);
                }

                // 2. Commit Physical Form
                finalTd.size = new Vector3(config.Bounds.Width, targetSizeY, config.Bounds.Length);

                await Task.Yield();
                if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();

                // 3. Process Elevation
                float[,] fHeights = new float[targetHeightRes, targetHeightRes];
                float[] flatTH = new float[targetHeightRes * targetHeightRes];
                cache.TargetHeights.CopyTo(flatTH);
                Buffer.BlockCopy(flatTH, 0, fHeights, 0, flatTH.Length * sizeof(float));

                finalTd.SetHeightsDelayLOD(0, 0, fHeights);

                await Task.Yield();
                if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();


                // =========================================================================
                // CRITICAL ARCHITECTURAL FIX: Atomic Synchronization Blocks
                // The assignment of Prototypes (what exists) and their respective Data (how 
                // it is blended) are now strictly coupled. Removing the Yields here prevents 
                // Unity 6 URP from aggressively auto-generating default monolithic textures 
                // during frame ticks.
                // =========================================================================

                // 4. Process Material Arrays (Synchronous Layer & Splatmap Injection)
                await Task.Yield();
                if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();

                // ---> START DECOUPLED PAYLOAD LOGIC
                float[,,] pendingAlphamaps = null;

                if (masterLayers.Count > 0)
                {
                    float[,,] fAlphas = new float[targetAlphaRes, targetAlphaRes, masterLayers.Count];
                    float[] flatTA = new float[cache.TargetAlphas.Length];
                    cache.TargetAlphas.CopyTo(flatTA);

                    Buffer.BlockCopy(flatTA, 0, fAlphas, 0, flatTA.Length * sizeof(float));

                    finalTd.terrainLayers = masterLayers.ToArray();

                    // ARCHITECTURE FIX: We NO LONGER call finalTd.SetAlphamaps(0, 0, fAlphas) here.
                    // Instead, cache the array in our payload to survive the serialization wipe.
                    pendingAlphamaps = fAlphas;
                }

                // 5. Process Environment Detailing (Synchronous Detail Prototype & Density Injection)
                if (masterDetails.Count > 0)
                {
                    finalTd.detailPrototypes = masterDetails.ToArray();

                    int[] flatTD = new int[cache.TargetDetails.Length];
                    cache.TargetDetails.CopyTo(flatTD);

                    for (int d = 0; d < masterDetails.Count; d++)
                    {
                        int[,] d2D = new int[targetDetailRes, targetDetailRes];
                        for (int y = 0; y < targetDetailRes; y++)
                        {
                            for (int x = 0; x < targetDetailRes; x++)
                            {
                                d2D[y, x] = flatTD[y * (targetDetailRes * masterDetails.Count) + x * masterDetails.Count + d];
                            }
                        }
                        finalTd.SetDetailLayer(0, 0, d, d2D);

                        // ARCHITECTURE FIX: Editor Hang Optimization
                        // Injecting high-density maps serially on 4K grids entirely blocks the main thread.
                        // We safely yield periodically so the OS doesn't throw a lock-up warning.
                        await Task.Yield();
                        if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();
                    }
                }

                // 6. Process Holes
                bool[,] fHoles = new bool[targetHolesRes, targetHolesRes];
                bool[] flatTargetHoles = new bool[cache.TargetHoles.Length];
                cache.TargetHoles.CopyTo(flatTargetHoles);
                int hoIdx = 0;
                for (int y = 0; y < targetHolesRes; y++)
                    for (int x = 0; x < targetHolesRes; x++)
                        fHoles[y, x] = flatTargetHoles[hoIdx++];
                finalTd.SetHoles(0, 0, fHoles);

                // 7. Process Trees (Synchronous Tree Prototype & Instance Injection)
                if (masterTrees.Count > 0)
                {
                    finalTd.treePrototypes = masterTrees.ToArray();
                    finalTd.SetTreeInstances(cache.TargetTrees.AsArray().ToArray(), true);
                }

                // =========================================================================
                // End of Atomic Phase - It is now safe to yield to the main thread.
                // =========================================================================

                await Task.Yield();
                if (cancelToken.IsCancellationRequested) throw new TaskCanceledException();

                // 8. Terrain Initialization & Configuration Settings
                finalTerrain = Terrain.CreateTerrainGameObject(finalTd).GetComponent<Terrain>();
                finalTerrain.transform.position = new Vector3(config.Bounds.XMin, globalMinY, config.Bounds.ZMin);

                if (config.CopySettingsFromFirstTerrain && firstSrcData != null)
                {
                    Terrain src = validTerrains.FirstOrDefault(t => t.terrainData == firstSrcData);
                    if (src != null)
                    {
                        finalTerrain.materialTemplate = src.materialTemplate;
                        finalTerrain.drawInstanced = src.drawInstanced;
                        finalTerrain.drawHeightmap = src.drawHeightmap;
                        finalTerrain.drawTreesAndFoliage = src.drawTreesAndFoliage;
                        finalTerrain.basemapDistance = src.basemapDistance;
                        finalTerrain.detailObjectDistance = src.detailObjectDistance;
                        finalTerrain.detailObjectDensity = src.detailObjectDensity;
                        finalTerrain.treeDistance = src.treeDistance;
                        finalTerrain.treeBillboardDistance = src.treeBillboardDistance;
                        finalTerrain.treeCrossFadeLength = src.treeCrossFadeLength;
                        finalTerrain.treeMaximumFullLODCount = src.treeMaximumFullLODCount;
                        finalTerrain.shadowCastingMode = src.shadowCastingMode;
                        finalTerrain.reflectionProbeUsage = src.reflectionProbeUsage;
                        finalTerrain.heightmapPixelError = src.heightmapPixelError;
                    }

                    finalTd.enableHolesTextureCompression = firstSrcData.enableHolesTextureCompression;
                }

                await Task.Yield();

                // URP BaseMap dirtying failsafe - forces the low-res aggregated 
                // distance texture to regenerate matching the newly injected splatmaps.
                finalTd.SetBaseMapDirty();

                finalTd.SyncHeightmap();
                finalTerrain.Flush();

                sw.Stop();
                onProgress?.Invoke(1.0f);
                isSuccess = true;

                // Transmit the payload safely inside the result
                onComplete?.Invoke(new MergerResult
                {
                    Success = true,
                    MergedTerrain = finalTerrain,
                    MergedTerrainData = finalTd,
                    ExecutionTime = sw.Elapsed,
                    GeneratedAlphamaps = pendingAlphamaps
                });
            }
            catch (TaskCanceledException)
            {
                onComplete?.Invoke(new MergerResult { Success = false, ErrorMessage = "Operation Cancelled." });
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"Merge Error: {ex.Message}\n{ex.StackTrace}");
                onComplete?.Invoke(new MergerResult { Success = false, ErrorMessage = ex.Message });
            }
            finally
            {
                // ARCHITECTURE FIX: Force completion natively to prevent multi-threaded race conditions  
                // over unmanaged pointers before we wipe the arrays below.
                masterJobHandle.Complete();

                if (!isSuccess)
                {
                    if (finalTerrain != null && finalTerrain.gameObject != null)
                    {
                        if (Application.isPlaying) UnityEngine.Object.Destroy(finalTerrain.gameObject);
                        else UnityEngine.Object.DestroyImmediate(finalTerrain.gameObject);
                    }
                    if (finalTd != null)
                    {
                        // ARCHITECTURE FIX: Stripped dangerous 'true' parameter entirely to strictly protect Asset Database.
                        if (Application.isPlaying) UnityEngine.Object.Destroy(finalTd);
                        else UnityEngine.Object.DestroyImmediate(finalTd);
                    }
                }

                // Native memory leak resolved: Unconditional cache disposal safely checks `.IsCreated` internally.
                // Eradicates unmanaged leaks globally, unconditionally overriding any inner execution exceptions.
                cache.Dispose();

                _isProcessing = false;
            }
        }
    }
}