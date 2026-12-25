# OpenCampfire.ControlApi

This project contains the loopback control API: the `/api` endpoints that the
terminal CLI and the browser UI use to operate the app. It is a library
component hosted by [`OpenCampfire.App`](../OpenCampfire.App/README.md), not a
separate process, and shares the app's loopback-only listener with
[`OpenCampfire.WebApp`](../OpenCampfire.WebApp/README.md).

The browser and terminal client use the same API and therefore control the
same Core instance.
