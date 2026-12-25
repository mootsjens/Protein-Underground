# The crew's statue

Makes `Assets/_Project/Resources/CrewStatue.obj`: one continuous body in a front double biceps, about 38,500 triangles.

- `sculpt.py`: the MakeHuman base body, its shape targets and the pose.
- `build.py`: the muscles (painted as outlines on the front and the back), the trunks and the hair.
- `export.py`: thins it out, keeps the shading of the full sculpture and writes the OBJ in metres, with a preview in `e1.png`. The small `.mtl` beside it has to come along: without it Unity merges skin, trunks and hair into one submesh.

Run it outside `Assets`, with Python 3.13: `pip install bpy numpy scipy pillow`, then

    MPFB=<folder with 3dobjs, rigs and targets> python export.py

The folder is `data/mpfb2` from the MPFB2 add-on. The PyPI package `anny` 0.6.2 carries the same files. They are CC0 1.0.
