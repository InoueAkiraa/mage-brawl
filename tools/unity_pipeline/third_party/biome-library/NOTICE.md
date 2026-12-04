# Brawl Arcano biome library — CC0 inputs

Sources from the official [Poly Haven asset library](https://polyhaven.com/) under [CC0 1.0](https://polyhaven.com/license). See `source-lock.json` for authors, original resources, file URLs, MD5/SHA-256 and sizes. No paid service or license restriction on commercial distribution.

- Two actual island tree source meshes adapted into three-stage woodland trees: retain imported trunk/branch geometry (reduced, with UVs preserved); leaf crowns reconstructed from sampled source leaf-cloud locations/UVs to reduce the source's million-triangle canopy. 
- Twenty-two grass variants, one stump and one log are normalized and decimated. All 26 FBX files round-trip validated for UVs, normals and nondegenerate triangles in Blender.
- Forty PBR texture maps and four resized, graded panoramic skies. The sunny panorama's lower hemisphere is replaced with an original procedural cloud field. The forest panorama and night/storm variations are color-graded for the game.

Original large downloads are ignored locally; these derivatives and their manifests are versioned for offline reproducibility. Run `fetch_biome_library.py`, `adapt_biome_library.py` and `grade_biome_library.py` only when regenerating the library from source.
