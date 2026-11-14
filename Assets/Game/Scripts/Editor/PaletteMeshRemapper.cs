using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Editor-only: imported source meshes are never modified or reimported.
    public static class PaletteMeshRemapper
    {
        const int PaletteBands = 8; // 256px palette, with 32px-wide colour ramps.
        const MeshUpdateFlags CopyFlags = MeshUpdateFlags.DontRecalculateBounds
            | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        public static Mesh RemapCopy(Mesh source, Func<Vector2, Vector2> map, out int repairedTriangles)
        {
            if (!source) throw new ArgumentNullException(nameof(source));
            if (map == null) throw new ArgumentNullException(nameof(map));
            var sourceUV = source.uv;
            if (sourceUV.Length != source.vertexCount || !source.HasVertexAttribute(VertexAttribute.TexCoord0))
                throw new InvalidOperationException(source.name + " needs one palette UV per vertex.");

            var targetUV = new List<Vector2>(sourceUV.Length);
            var origins = new List<int>(sourceUV.Length);
            for (int i = 0; i < sourceUV.Length; i++)
            {
                targetUV.Add(CheckedMap(map, sourceUV[i], source.name));
                origins.Add(i);
            }

            var indices = new int[source.subMeshCount][];
            var descriptors = new SubMeshDescriptor[source.subMeshCount];
            repairedTriangles = 0;
            int largestRawIndex = 0;
            for (int s = 0; s < source.subMeshCount; s++)
            {
                descriptors[s] = source.GetSubMesh(s);
                indices[s] = source.GetIndices(s, false);
                var values = indices[s];
                int baseVertex = descriptors[s].baseVertex;
                if (descriptors[s].topology == MeshTopology.Triangles)
                {
                    if (values.Length % 3 != 0)
                        throw new InvalidOperationException(source.name + " has incomplete triangles.");
                    for (int t = 0; t < values.Length; t += 3)
                    {
                        int a = values[t] + baseVertex, b = values[t + 1] + baseVertex, c = values[t + 2] + baseVertex;
                        CheckIndex(a, source.vertexCount, source.name);
                        CheckIndex(b, source.vertexCount, source.name);
                        CheckIndex(c, source.vertexCount, source.name);
                        if (SameRamp(targetUV[a], targetUV[b]) && SameRamp(targetUV[a], targetUV[c])) continue;

                        // Interpolation across palette bands would add unrelated colours.
                        // Only that triangle is split; neighbouring faces keep their UVs.
                        Vector2 flat = CheckedMap(map, (sourceUV[a] + sourceUV[b] + sourceUV[c]) / 3f, source.name);
                        for (int corner = 0; corner < 3; corner++)
                        {
                            int oldVertex = values[t + corner] + baseVertex;
                            values[t + corner] = origins.Count - baseVertex;
                            origins.Add(oldVertex);
                            targetUV.Add(flat);
                        }
                        repairedTriangles++;
                    }
                }
                foreach (int index in values) largestRawIndex = Math.Max(largestRawIndex, index);
            }

            Mesh copy = null;
            try
            {
                copy = Object.Instantiate(source);
                copy.name = source.name;
                if (repairedTriangles == 0)
                {
                    SetUV0(copy, source, targetUV);
                    return copy;
                }

                if (source.blendShapeCount != 0 || source.bindposes.Length != 0
                    || source.HasVertexAttribute(VertexAttribute.BlendWeight)
                    || source.HasVertexAttribute(VertexAttribute.BlendIndices))
                    throw new InvalidOperationException(source.name + " needs a skinned/blend-shape-aware palette repair.");

                CopySplitVertexBuffers(source, copy, origins, targetUV);
                if (largestRawIndex > ushort.MaxValue && copy.indexFormat == IndexFormat.UInt16)
                    copy.indexFormat = IndexFormat.UInt32;
                copy.subMeshCount = source.subMeshCount;
                for (int s = 0; s < source.subMeshCount; s++)
                {
                    var original = descriptors[s];
                    copy.SetIndices(indices[s], original.topology, s, false, original.baseVertex);
                    var updated = copy.GetSubMesh(s);
                    updated.bounds = original.bounds;
                    copy.SetSubMesh(s, updated, CopyFlags);
                }
                copy.bounds = source.bounds;
                return copy;
            }
            catch
            {
                if (copy) Object.DestroyImmediate(copy);
                throw;
            }
        }

        static void CheckIndex(int index, int count, string name)
        {
            if ((uint)index >= (uint)count) throw new InvalidOperationException(name + " has an invalid vertex index.");
        }

        static Vector2 CheckedMap(Func<Vector2, Vector2> map, Vector2 uv, string name)
        {
            var value = map(uv);
            if (float.IsNaN(value.x) || float.IsInfinity(value.x) || float.IsNaN(value.y) || float.IsInfinity(value.y)
                || value.x < 0 || value.x > 1 || value.y < 0 || value.y > 1)
                throw new InvalidOperationException(name + " has an invalid destination palette UV: " + value);
            return value;
        }

        static bool SameRamp(Vector2 a, Vector2 b)
        {
            return Band(a.x) == Band(b.x) && Band(a.y) == Band(b.y);
        }

        static int Band(float value) => Mathf.Min(PaletteBands - 1, Mathf.FloorToInt(value * PaletteBands));

        static void SetUV0(Mesh copy, Mesh source, List<Vector2> target)
        {
            int dimension = source.GetVertexAttributeDimension(VertexAttribute.TexCoord0);
            if (dimension == 2) { copy.SetUVs(0, target); return; }
            var original = new List<Vector4>();
            source.GetUVs(0, original);
            if (dimension == 3)
            {
                var values = new List<Vector3>(target.Count);
                for (int i = 0; i < target.Count; i++) values.Add(new Vector3(target[i].x, target[i].y, original[i].z));
                copy.SetUVs(0, values);
            }
            else if (dimension == 4)
            {
                for (int i = 0; i < target.Count; i++) original[i] = new Vector4(target[i].x, target[i].y, original[i].z, original[i].w);
                copy.SetUVs(0, original);
            }
            else throw new InvalidOperationException(source.name + " needs at least two UV0 components.");
        }

        static void CopySplitVertexBuffers(Mesh source, Mesh destination, List<int> origins, List<Vector2> targetUV)
        {
            var attributes = source.GetVertexAttributes();
            var originalUV = new List<Vector4>();
            source.GetUVs(0, originalUV);
            // Only UV0 may change format. Every other channel is copied byte-for-byte,
            // including packed normals, colours, tangents and all auxiliary UV channels.
            for (int i = 0; i < attributes.Length; i++)
            {
                if (attributes[i].attribute != VertexAttribute.TexCoord0) continue;
                var attribute = attributes[i];
                if (attribute.dimension < 2) throw new InvalidOperationException(source.name + " needs two UV0 components.");
                attribute.format = VertexAttributeFormat.Float32;
                attributes[i] = attribute;
            }

            using (var snapshot = MeshUtility.AcquireReadOnlyMeshData(source))
            {
                var data = snapshot[0];
                var buffers = new byte[source.vertexBufferCount][];
                for (int stream = 0; stream < buffers.Length; stream++)
                {
                    var bytes = data.GetVertexData<byte>(stream);
                    buffers[stream] = new byte[bytes.Length];
                    bytes.CopyTo(buffers[stream]);
                }

                destination.SetVertexBufferParams(origins.Count, attributes);
                for (int stream = 0; stream < destination.vertexBufferCount; stream++)
                {
                    int stride = destination.GetVertexBufferStride(stream);
                    var bytes = new byte[checked(origins.Count * stride)];
                    foreach (var attribute in attributes)
                    {
                        if (attribute.stream != stream) continue;
                        int targetOffset = destination.GetVertexAttributeOffset(attribute.attribute);
                        if (attribute.attribute == VertexAttribute.TexCoord0)
                        {
                            for (int v = 0; v < origins.Count; v++)
                            {
                                int offset = v * stride + targetOffset;
                                WriteFloat(bytes, offset, targetUV[v].x);
                                WriteFloat(bytes, offset + 4, targetUV[v].y);
                                if (attribute.dimension > 2) WriteFloat(bytes, offset + 8, originalUV[origins[v]].z);
                                if (attribute.dimension > 3) WriteFloat(bytes, offset + 12, originalUV[origins[v]].w);
                            }
                        }
                        else
                        {
                            int oldStream = source.GetVertexAttributeStream(attribute.attribute);
                            int oldStride = source.GetVertexBufferStride(oldStream);
                            int oldOffset = source.GetVertexAttributeOffset(attribute.attribute);
                            int byteCount = FormatSize(attribute.format) * attribute.dimension;
                            for (int v = 0; v < origins.Count; v++)
                                Buffer.BlockCopy(buffers[oldStream], origins[v] * oldStride + oldOffset,
                                    bytes, v * stride + targetOffset, byteCount);
                        }
                    }
                    destination.SetVertexBufferData(bytes, 0, 0, bytes.Length, stream, CopyFlags);
                }
            }
        }

        static void WriteFloat(byte[] bytes, int offset, float value)
        {
            // Editor-only and infrequent; BitConverter keeps this portable without unsafe code.
            Buffer.BlockCopy(BitConverter.GetBytes(value), 0, bytes, offset, 4);
        }

        static int FormatSize(VertexAttributeFormat format)
        {
            switch (format)
            {
                case VertexAttributeFormat.Float32:
                case VertexAttributeFormat.UInt32:
                case VertexAttributeFormat.SInt32: return 4;
                case VertexAttributeFormat.Float16:
                case VertexAttributeFormat.UNorm16:
                case VertexAttributeFormat.SNorm16:
                case VertexAttributeFormat.UInt16:
                case VertexAttributeFormat.SInt16: return 2;
                case VertexAttributeFormat.UNorm8:
                case VertexAttributeFormat.SNorm8:
                case VertexAttributeFormat.UInt8:
                case VertexAttributeFormat.SInt8: return 1;
                default: throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported vertex format.");
            }
        }

        // Index values and vertex count may change when a face is split. The rendered
        // geometry signature deliberately hashes the ordered indexed geometry instead.
        public static string GeometrySignature(Mesh mesh)
        {
            if (!mesh) throw new ArgumentNullException(nameof(mesh));
            var positions = mesh.vertices;
            var normals = mesh.normals;
            using (var hash = SHA256.Create())
            using (var stream = new CryptoStream(Stream.Null, hash, CryptoStreamMode.Write))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write("PaletteGeometry-v1");
                writer.Write(mesh.subMeshCount);
                writer.Write(normals.Length == positions.Length);
                Write(writer, mesh.bounds.center); Write(writer, mesh.bounds.extents);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var descriptor = mesh.GetSubMesh(s);
                    var indices = mesh.GetIndices(s, true);
                    writer.Write((int)descriptor.topology);
                    writer.Write(indices.Length);
                    Write(writer, descriptor.bounds.center); Write(writer, descriptor.bounds.extents);
                    foreach (int index in indices)
                    {
                        CheckIndex(index, positions.Length, mesh.name);
                        Write(writer, positions[index]);
                        if (normals.Length == positions.Length) Write(writer, normals[index]);
                    }
                }
                writer.Flush();
                stream.FlushFinalBlock();
                return BitConverter.ToString(hash.Hash).Replace("-", "").ToLowerInvariant();
            }
        }

        static void Write(BinaryWriter writer, Vector3 value)
        { writer.Write(value.x); writer.Write(value.y); writer.Write(value.z); }
    }
}
