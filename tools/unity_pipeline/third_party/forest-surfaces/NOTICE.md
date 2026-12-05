# Woodland surface reference scans

Four materials from the official [Poly Haven](https://polyhaven.com/) library, published under [CC0 1.0](https://polyhaven.com/license). Original 1k JPEG albedo, OpenGL tangent normals, roughness and AO are preserved in this folder for offline reproducibility. Source URL, authors, official MD5 and local SHA-256 are in `source-lock.json`; all hashes are verified before generating Unity textures. No proprietary packs, paid service, or game assets copied from another game.

| Source | Authors | Use |
|---|---|---|
| [forest_ground_04](https://polyhaven.com/a/forest_ground_04) | Rob Tuytel, Rico Cilliers | Gravel and mossy banks |
| [forest_ground_06](https://polyhaven.com/a/forest_ground_06) | Charlotte Baglioni | Compacted woodland soil |
| [leaves_forest_ground](https://polyhaven.com/a/leaves_forest_ground) | Dario Barresi, Dimitrios Savva | Leaf-litter patches |
| [bark_brown_02](https://polyhaven.com/a/bark_brown_02) | Rob Tuytel | Ancient oak and roots |

The game's five Unity PBR sets are artistically graded in `forest_surface_material.py`. The fourth set combines the audited scans with the project's own moss. Roughness is converted to smoothness; occlusion occupies the unused green channel in the packed texture; original per-map AO is preserved. Attribution above is retained for provenance. CC0 permits commercial reuse and modification; verify other assets separately.
