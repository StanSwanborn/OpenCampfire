# OpenCampfire.Localhost

This project contains the browser UI and HTTP endpoints hosted by
[`OpenCampfire.App`](../OpenCampfire.App/README.md). It is a library component,
not a separate process. The app serves the UI at
`http://opencampfire.localhost:46150` and exposes its control API on the same
loopback-only listener.

The browser and terminal client use the same API and therefore control the
same Core instance.
