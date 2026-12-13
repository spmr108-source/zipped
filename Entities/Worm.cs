using Raylib_cs;
using System;
using System.Numerics;
using static Raylib_cs.Raylib;

namespace zipped
{
    /// <summary>
    /// Тестовый моб-червь со скелетной анимацией (4 кости) и CPU-скиннингом.
    /// </summary>
    /// <remarks>
    /// ВНИМАНИЕ: На текущий момент вырезан из основного цикла Program.cs.
    /// Используется как референс работы SkinnedMesh и Skeleton перед возвращением врагов в игру.
    /// </remarks>
    public unsafe class Worm
    {
        private SkinnedMesh _skinned;
        private Mesh _mesh;
        private Material _material;

        private Vector3 _currentPos;
        private Vector3 _targetPos;

        private float _jumpTimer;       // Таймер до следующего прыжка
        private float _jumpAnimTime;    // Текущее время анимации прыжка
        private bool _isJumping;        // Прыгает ли сейчас

        private const float JumpDuration = 0.5f;  // Длительность прыжка (сек)
        private const float JumpDistance = 10.0f; // Дистанция прыжка

        private Vector3 _startJumpPos;
        private Vector3 _endJumpPos;

        /// <summary>Инициализирует скелет из 4 костей, процедурный меш цилиндра и буферы скиннинга.</summary>
        public Worm(Vector3 spawnPosition)
        {
            _currentPos = spawnPosition;
            _targetPos = spawnPosition;
            _jumpTimer = 2.0f;

            // 1. Создаем скелет (4 кости, вытянутые горизонтально по оси X)
            var skel = new Skeleton(new (string, int, Vec3, Quat, float)[]
            {
                ("b0", -1, Vec3.Zero, Quat.Identity, 2.0f),
                ("b1",  0, new Vec3(2.0f, 0, 0), Quat.Identity, 2.0f),
                ("b2",  1, new Vec3(2.0f, 0, 0), Quat.Identity, 2.0f),
                ("b3",  2, new Vec3(2.0f, 0, 0), Quat.Identity, 2.0f),
            });

            // 2. Генерируем геометрию цилиндра и развесовку вершин по костям
            int segments = 12;
            int sides = 8;
            int totalVertices = (segments + 1) * sides;

            Vector3[] vertices = new Vector3[totalVertices];
            int[] boneIndices = new int[totalVertices * 4];
            float[] boneWeights = new float[totalVertices * 4];

            float length = 8.0f;
            float radius = 0.5f;

            for (int seg = 0; seg != segments + 1; seg++)
            {
                float t = (float)seg / segments;
                float x = t * length;

                float boneFloat = t * 3.0f;
                int b0 = Math.Clamp((int)MathF.Floor(boneFloat), 0, 3);
                int b1 = Math.Clamp(b0 + 1, 0, 3);
                float w1 = boneFloat - b0;
                float w0 = 1.0f - w1;

                for (int side = 0; side != sides; side++)
                {
                    float angle = (float)side / sides * MathF.PI * 2.0f;
                    int idx = seg * sides + side;

                    vertices[idx] = new Vector3(x, MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);

                    boneIndices[idx * 4 + 0] = b0;
                    boneIndices[idx * 4 + 1] = b1;
                    boneWeights[idx * 4 + 0] = w0;
                    boneWeights[idx * 4 + 1] = w1;
                }
            }

            // 3. Собираем индексы треугольников оболочки цилиндра
            int quadCount = segments * sides;
            int indexCount = quadCount * 6;
            uint[] meshIndices = new uint[indexCount];
            ushort* indices = (ushort*)MemAlloc((uint)(indexCount * sizeof(ushort)));

            int ptr = 0;
            for (int seg = 0; seg != segments; seg++)
            {
                for (int side = 0; side != sides; side++)
                {
                    int nextSide = (side + 1) % sides;
                    ushort v00 = (ushort)(seg * sides + side);
                    ushort v01 = (ushort)(seg * sides + nextSide);
                    ushort v10 = (ushort)((seg + 1) * sides + side);
                    ushort v11 = (ushort)((seg + 1) * sides + nextSide);

                    meshIndices[ptr] = v00; indices[ptr++] = v00;
                    meshIndices[ptr] = v10; indices[ptr++] = v10;
                    meshIndices[ptr] = v11; indices[ptr++] = v11;

                    meshIndices[ptr] = v00; indices[ptr++] = v00;
                    meshIndices[ptr] = v11; indices[ptr++] = v11;
                    meshIndices[ptr] = v01; indices[ptr++] = v01;
                }
            }

            Matrix4x4[] invBind = new Matrix4x4[4];
            for (int i = 0; i != 4; i++) invBind[i] = Matrix4x4.Identity;

            _skinned = new SkinnedMesh(skel, vertices, meshIndices, boneIndices, boneWeights, invBind);

            // 4. Загружаем меш в GPU
            _mesh = new Mesh();
            _mesh.VertexCount = totalVertices;
            _mesh.TriangleCount = quadCount * 2;
            _mesh.Vertices = (float*)MemAlloc((uint)(totalVertices * 3 * sizeof(float)));
            _mesh.Indices = indices;

            for (int i = 0; i != totalVertices; i++)
            {
                _mesh.Vertices[i * 3 + 0] = vertices[i].X;
                _mesh.Vertices[i * 3 + 1] = vertices[i].Y;
                _mesh.Vertices[i * 3 + 2] = vertices[i].Z;
            }

            UploadMesh(ref _mesh, true);

            _material = LoadMaterialDefault();
            _material.Maps[(int)MaterialMapIndex.Diffuse].Color = new Color(180, 60, 80, 255);
        }

        /// <summary>Обновляет ИИ прыжка к игроку, позу костей и перезаливает деформированные вершины в GPU.</summary>
        public unsafe void Update(float dt, Vector3 playerPos)
        {
            if (_isJumping)
            {
                _jumpAnimTime += dt;
                float t = _jumpAnimTime / JumpDuration;
                if (t >= 1.0f)
                {
                    t = 1.0f;
                    _isJumping = false;
                    _currentPos = _endJumpPos;
                    _jumpTimer = 2.0f;
                }

                Vector3 flatPos = Vector3.Lerp(_startJumpPos, _endJumpPos, t);
                float height = MathF.Sin(t * MathF.PI) * 5.0f;
                _currentPos = new Vector3(flatPos.X, flatPos.Y + height, flatPos.Z);

                for (int i = 1; i != 4; i++)
                {
                    float angle = -MathF.Sin(t * MathF.PI) * 0.8f * i;
                    _skinned.Skeleton[i].Local.Rotation = Quat.FromAxisAngle(new Vec3(0, 0, 1), angle);
                }
            }
            else
            {
                _jumpTimer -= dt;

                for (int i = 1; i != 4; i++)
                {
                    float angle = MathF.Sin(_jumpTimer * 10.0f + i) * 0.1f;
                    _skinned.Skeleton[i].Local.Rotation = Quat.FromAxisAngle(new Vec3(0, 0, 1), angle);
                }

                if (_jumpTimer <= 0f)
                {
                    _isJumping = true;
                    _jumpAnimTime = 0f;
                    _startJumpPos = _currentPos;

                    Vector3 dir = playerPos - _currentPos;
                    dir.Y = 0;
                    if (dir.LengthSquared() > 0.001f) dir = Vector3.Normalize(dir);
                    else dir = new Vector3(0, 0, 1);

                    _endJumpPos = _currentPos + dir * JumpDistance;
                }
            }

            _skinned.Skeleton[0].Local.Position = new Vec3(_currentPos.X, _currentPos.Y, _currentPos.Z);
            _skinned.Update();

            for (int i = 0; i != _skinned.DeformedVertices.Length; i++)
            {
                _mesh.Vertices[i * 3 + 0] = _skinned.DeformedVertices[i].X;
                _mesh.Vertices[i * 3 + 1] = _skinned.DeformedVertices[i].Y;
                _mesh.Vertices[i * 3 + 2] = _skinned.DeformedVertices[i].Z;
            }
            UpdateMeshBuffer(_mesh, 0, _mesh.Vertices, _mesh.VertexCount * 3 * sizeof(float), 0);
        }

        /// <summary>Отрисовывает меш червя в 3D-сцене.</summary>
        public void Draw()
        {
            DrawMesh(_mesh, _material, Matrix4x4.Identity);
        }

        /// <summary>Освобождает неуправляемую память меша и материала.</summary>
        public void Unload()
        {
            UnloadMesh(_mesh);
            UnloadMaterial(_material);
        }
    }
}
