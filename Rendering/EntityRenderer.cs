using CLIENT.Data.Presentation;
using CORE.Runtime.Logger;
using CORE.Runtime.Resources;
using CORE.Runtime.Settings;
using System;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace CLIENT.Runtime.Presentation
{
    public class EntityRenderer
    {
        Mesh mesh;
        Material material;
        int maxInstances;

        ComputeBuffer dataBuffer;
        ComputeBuffer configBuffer;
        ComputeBuffer argsBuffer;

        EntityRenderData[] instanceData;
        EntityRenderConfig[] instanceConfig;

        Bounds drawBounds;

        //Cannot be async, due to mesh and buffer
        public void Initialize()
        {
            maxInstances = EntitySettings.ENTITY_VISIBLECOUNT;
            instanceData = new EntityRenderData[maxInstances];
            instanceConfig = new EntityRenderConfig[maxInstances];

            mesh = CreateQuad();
            material = new Material(Shader.Find("Entity/EntityInstance"));

            configBuffer = new ComputeBuffer(
                maxInstances,
                UnsafeUtility.SizeOf<EntityRenderConfig>(),
                ComputeBufferType.Structured
            );
            dataBuffer = new ComputeBuffer(
                maxInstances,
                UnsafeUtility.SizeOf<EntityRenderData>(),
                ComputeBufferType.Structured
            );
            uint[] args = new uint[5];
            args[0] = mesh.GetIndexCount(0);
            args[1] = (uint)maxInstances;
            args[2] = mesh.GetIndexStart(0);
            args[3] = mesh.GetBaseVertex(0);
            args[4] = 0;

            argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
            argsBuffer.SetData(args);

            // Atlas: tileUV.x, tileUV.y, columns, rows
            material.SetVector("_AtlasSize", new Vector4(
                .25f,
                .25f,
                4,
                4
            ));
            material.SetFloat("_ScaleMin", EntitySettings.ENTITY_SIZE_MIN);
            material.SetFloat("_ScaleMax", EntitySettings.ENTITY_SIZE_MAX);
            material.SetInt("_MaxTextureIndex", 16 - 1);
            material.SetFloat("_VerticalAnimScale", .3f);//forward move on attack
            material.SetFloat("_SpringAnimScale", .3f);//damage scale up on hit

            material.SetVectorArray($"_Palette", GameResourcesManager.GetColorPallete());

            drawBounds = new Bounds(Vector3.zero, new Vector3(1000, 1000, 1000));

            material.SetBuffer("_InstanceConfig", configBuffer);
            material.SetBuffer("_InstanceData", dataBuffer);

            ClearInstances();
            UploadConfig();
            UploadData();
        }
        void ClearInstances()
        {
            for (int i = 0; i < maxInstances; i++)
            {
                //ushort px = (ushort)(Mathf.Sin((Time.time * .2f)) * 1000 + 1000);
                //ushort py = (ushort)(Mathf.Sin((Time.time * .2f + 2) + 5) * 1500 + 2500);

                //byte rot = (byte)Random.Range(0, 255);//0 facing north 
                //byte health = 255;//255 full - 0 dead
                //byte vAnim = 0;//0 no anim, 255 - full anim
                //byte sAnim = 0;//0 no anim, 255 - full anim

                //byte color = (byte)Random.Range(1, 11);//color palette index
                //byte scale = 127; // 127 1mx1m and others scale 0-2
                //ushort texId = (ushort)Random.Range(0, 15);//get from entity data

                ushort px = ushort.MaxValue;
                ushort py = ushort.MaxValue;

                byte rot = 0;//0 facing north 
                byte health = 0;//255 full - 0 dead
                byte vAnim = 0;//0 no anim, 255 - full anim
                byte sAnim = 0;//0 no anim, 255 - full anim

                byte color = 0;//color palette index
                byte scale = 0; // 127 1mx1m and others scale 0-2
                ushort texId = 1;//get from entity data

                SetInstance(i,
                    px, py,
                    rot, health, vAnim, sAnim,
                    color, scale, texId);
            }
        }
        void SetInstance(int id,
            ushort posX, ushort posY,
            byte rotation, byte health, byte vAnim, byte sAnim,
            byte colorIndex, byte scale, ushort textureIndex)
        {
            EntityRenderData data;
            data.pos = RenderDataPacker.PackUshorts(posX, posY);
            data.rotHealthAnims = RenderDataPacker.Pack4Bytes(rotation, health, vAnim, sAnim);

            instanceData[id] = data;

            EntityRenderConfig config;
            config.colScaleTex = RenderDataPacker.PackByteByteUshort(colorIndex, scale, textureIndex);

            instanceConfig[id] = config;
        }
        public void SetInstanceConfig(int id, EntityRenderConfig config)
        {
            instanceConfig[id] = config;
            UploadConfig();
        }
        public void SetInstanceData(int id, EntityRenderData data)
        {
            instanceData[id] = data;
            UploadData();
        }
        public void SetInstancePosition(int id, ushort posX, ushort posY, byte rotationPercent)
        {
            EntityRenderData data = instanceData[id];

            int dx = posX - (ushort)(data.pos & 0xFFFF);
            int dy = posY - (ushort)(data.pos >> 16);

            data.pos = RenderDataPacker.PackUshorts(posX, posY);

            data.rotHealthAnims = RenderDataPacker.SetRotByte(data.rotHealthAnims, rotationPercent);
            // If movement is tiny -> keep old rotation (avoid jitter)
            //if (dx * dx + dy * dy > 1) // 1 = (0.01 grid step)^2
            //{
            //    // Compute desired angle
            //    float angle = Mathf.Atan2((float)dy, (float)dx) * Mathf.Rad2Deg;
            //    if (angle < 0f) angle += 360f;

            //    byte targetRotation = (byte)Mathf.RoundToInt(angle * (180f / 360f));

            //    byte prevRot = (byte)(data.rotHealthAnims & 0xFF);
            //    // Smooth interpolate in BYTE space (0–255 circular)
            //    byte smoothed = SmoothAngleByte(prevRot, targetRotation, .1f);

            //    data.rotHealthAnims = RenderDataPacker.SetRotByte(data.rotHealthAnims, smoothed);
            //}

            instanceData[id] = data;
        }
        static byte SmoothAngleByte(byte prev, byte target, float t)
        {
            int p = prev;
            int tg = target;

            // Shortest direction around the circle (mod 256)
            int diff = ((tg - p + 128) & 0xFF) - 128;

            int result = p + Mathf.RoundToInt(diff * t);

            return (byte)(result & 0xFF);
        }

        public void SetInstanceHealth(int id, byte health)
        {
            instanceData[id].rotHealthAnims = RenderDataPacker.SetHealthByte(instanceData[id].rotHealthAnims, health);
        }
        public void SetInstanceRotation(int id, byte rotation)
        {
            instanceData[id].rotHealthAnims = RenderDataPacker.SetRotByte(instanceData[id].rotHealthAnims, rotation);
        }
        public void SetInstanceAttacked(int id)
        {
            instanceData[id].rotHealthAnims = RenderDataPacker.SetVAnimBytes(instanceData[id].rotHealthAnims, 255);
        }
        public void SetInstanceDamaged(int id)
        {
            instanceData[id].rotHealthAnims = RenderDataPacker.SetSAnimBytes(instanceData[id].rotHealthAnims, 255);
        }
        void SetInstanceHealthAnimations(int id,
            byte health, byte vAnim, byte sAnim)
        {
            EntityRenderData data = instanceData[id];
            byte prevRot = (byte)(data.rotHealthAnims & 0xFF);
            data.rotHealthAnims = RenderDataPacker.Pack4Bytes(prevRot, health, vAnim, sAnim);

            instanceData[id] = data;
        }

        public void UpdateData()
        {
            UploadData();
        }
        void UploadConfig()
        {
            configBuffer.SetData(instanceConfig);
        }
        void UploadData()
        {
            dataBuffer.SetData(instanceData);
        }

        public void HideInstance(int id)
        {
            SetInstancePosition(id, ushort.MaxValue, ushort.MaxValue, 0);
            SetInstanceHealthAnimations(id, 0, 0, 0);
        }

        public void UpdateAnimations()
        {
            //update rotations?
            bool changed = false;
            for (int i = 0; i < instanceData.Length; i++)
            {
                ref EntityRenderData instance = ref instanceData[i];
                if (((instance.rotHealthAnims >> 16) & 0xFF) > 0)
                {
                    instance.rotHealthAnims = RenderDataPacker.SetVAnimBytes(instance.rotHealthAnims,
                        (byte)Math.Clamp(((int)(instance.rotHealthAnims >> 16) & 0xFF) - 13, 0, 255));
                    changed = true;
                }
                if (((instance.rotHealthAnims >> 24) & 0xFF) > 0)
                {
                    instance.rotHealthAnims = RenderDataPacker.SetSAnimBytes(instance.rotHealthAnims,
                        (byte)Math.Clamp(((int)(instance.rotHealthAnims >> 24) & 0xFF) - 13, 0, 255));
                    changed = true;
                }
            }
            if (changed)
            {
                UploadData();
            }
        }
        public void DrawMeshes()
        {
            Graphics.DrawMeshInstancedIndirect(
                mesh,
                0,
                material,
                drawBounds,
                argsBuffer,
                0,
                null,
                UnityEngine.Rendering.ShadowCastingMode.Off,
                false
            );
        }
        public void Dispose()
        {
            material.SetBuffer("_InstanceConfig", configBuffer);
            material.SetBuffer("_InstanceData", dataBuffer);
            configBuffer?.Release();
            dataBuffer?.Release();
            argsBuffer?.Release();
        }
        static Mesh CreateQuad()
        {
            Mesh m = new Mesh();
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;

            Vector3[] verts = new Vector3[4];
            Vector2[] uvs = new Vector2[4];
            int[] tris = new int[6];

            verts[0] = new Vector3(-.5f, 0, -.5f);
            verts[1] = new Vector3(.5f, 0, -.5f);
            verts[2] = new Vector3(-.5f, 0, .5f);
            verts[3] = new Vector3(.5f, 0, .5f);

            uvs[0] = new Vector2(0, 0);
            uvs[1] = new Vector2(1, 0);
            uvs[2] = new Vector2(0, 1);
            uvs[3] = new Vector2(1, 1);

            tris[0] = 0; tris[1] = 2; tris[2] = 1;
            tris[3] = 2; tris[4] = 3; tris[5] = 1;

            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;

            m.RecalculateNormals();
            m.RecalculateBounds();

            return m;
        }
    }
}