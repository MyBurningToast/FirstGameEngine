#version 450

layout(location = 0) in vec3 a_Position;
layout(location = 1) in vec4 a_Color;
layout(location = 2) in vec2 a_TexCoord;

// the quads are already in world space, so only the camera is needed
layout(push_constant) uniform Constants
{
    mat4 u_ViewProjection;
} pc;

layout(location = 0) out vec4 v_Color;
layout(location = 1) out vec2 v_TexCoord;

void main()
{
    v_Color = a_Color;
    v_TexCoord = a_TexCoord;
    gl_Position = pc.u_ViewProjection * vec4(a_Position, 1.0);
}
