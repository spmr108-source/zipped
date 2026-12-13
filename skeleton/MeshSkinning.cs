using System;
using System.Numerics; // Используем System.Numerics для матриц (они быстрее)

public class SkinnedMesh
{
    public Skeleton Skeleton;
    public Vector3[] BindVertices;      // Исходные позиции вершин
    public Matrix4x4[] InverseBindMatrices; // Матрицы привязки (считаются один раз)

    public int[] BoneIndices;           // По 4 индекса костей на вершину
    public float[] BoneWeights;         // По 4 веса на вершину

    public Vector3[] DeformedVertices;  // Результат деформации
    public uint[] Indices;              // Индексы треугольников для отрисовки

    public SkinnedMesh(Skeleton skel, Vector3[] vertices, uint[] indices, int[] boneIndices, float[] boneWeights, Matrix4x4[] inverseBindMatrices)
    {
        Skeleton = skel;
        BindVertices = vertices;
        Indices = indices;
        BoneIndices = boneIndices;
        BoneWeights = boneWeights;
        InverseBindMatrices = inverseBindMatrices;

        DeformedVertices = new Vector3[vertices.Length];
        Array.Copy(BindVertices, DeformedVertices, vertices.Length);
    }

    public void Update()
    {
        Skeleton.UpdateWorld();

        // Сначала считаем мировые матрицы для всех костей
        var boneMatrices = new Matrix4x4[Skeleton.Bones.Length];
        for (int i = 0; i < Skeleton.Bones.Length; i++)
        {
            var b = Skeleton.Bones[i];

            // Строим матрицу из нашего Transform (Position, Rotation, Scale)
            var scale = Matrix4x4.CreateScale(b.World.Scale.X, b.World.Scale.Y, b.World.Scale.Z);
            var rot = Matrix4x4.CreateFromQuaternion(new Quaternion(b.World.Rotation.X, b.World.Rotation.Y, b.World.Rotation.Z, b.World.Rotation.W));
            var trans = Matrix4x4.CreateTranslation(b.World.Position.X, b.World.Position.Y, b.World.Position.Z);

            var worldMatrix = scale * rot * trans;

            // Умножаем на инвертированную привязку: GlobalPose * InverseBind
            boneMatrices[i] = InverseBindMatrices[i] * worldMatrix;
        }

        // Теперь деформируем каждую вершину
        for (int i = 0; i < BindVertices.Length; i++)
        {
            Vector3 skinnedPos = Vector3.Zero;

            for (int k = 0; k < 4; k++)
            {
                float weight = BoneWeights[i * 4 + k];
                if (weight <= 0.0001f) continue;

                int boneIdx = BoneIndices[i * 4 + k];
                var bindPoseMatrix = boneMatrices[boneIdx];

                // Применяем матрицу к вершине
                skinnedPos += Vector3.Transform(BindVertices[i], bindPoseMatrix) * weight;
            }

            DeformedVertices[i] = skinnedPos;
        }
    }
}