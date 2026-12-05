# Yonkers status

**Version:** Alpha 0.8

**Latest:** Keep the QA history in the repo. Alpha 0.8.

**Open issues:**

1. An empty-tank return can circle the pad instead of settling. This run was still returning at y 0.65 with fuel 0.
2. Aircraft are still box meshes, and tight turns bank to a knife edge.
3. Wall drag is a straight row or column, not a bent line.
4. Later waves stop adding bodies at 120.
5. A locked QA screenshot can fail its first save. This run rewrote `qa-screenshots/bottleneck.png` after one IOException.
