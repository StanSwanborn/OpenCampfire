# OpenCampfire.WebApp

This project contains the browser UI and the `/ws` + `/stream/watch` endpoints
hosted by [`OpenCampfire.App`](../OpenCampfire.App/README.md). It is a library
component, not a separate process. The app serves the UI at
`http://opencampfire.localhost:46150` and exposes the control API from
[`OpenCampfire.ControlApi`](../OpenCampfire.ControlApi/README.md) on the same
loopback-only listener.

The browser and terminal client use the same API and therefore control the
same Core instance.

The stream viewer is served at `/stream/watch` and uses the `/ws` WebSocket
endpoint. Query parameters on the viewer URL are currently ignored.
