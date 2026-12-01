
using System;
using UnityEngine;

public static class ResourcePieceMeshFactory
{
    public static Mesh Build(
        ResourcePieceVisualDefinition definition,
        int variantIndex)
    {
        if (definition == null)
            throw new ArgumentNullException(nameof(definition));

        if (variantIndex < 0 ||
            variantIndex >= definition.VariantCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(variantIndex)
            );
        }

        int seed = unchecked(
            definition.Seed + variantIndex * 1009
        );

        Mesh mesh = definition.Shape switch
        {
            ResourcePieceShape.Log =>
                LogMeshBuilder.Build(definition, seed),

            ResourcePieceShape.Rock =>
                RockMeshBuilder.Build(definition, seed),

            ResourcePieceShape.Nugget =>
                NuggetMeshBuilder.Build(definition, seed),

            ResourcePieceShape.Angular =>
                AngularMeshBuilder.Build(definition, seed),

            ResourcePieceShape.Crystal =>
                CrystalMeshBuilder.Build(definition, seed),

            _ => throw new NotSupportedException(
                $"Unsupported resource piece shape: {definition.Shape}"
            )
        };

        mesh.name =
            $"{definition.name}_Variant_{variantIndex + 1:00}";

        return mesh;
    }
}
