#version 450

layout(location = 0) in vec3 a_Position;
layout(location = 1) in vec4 a_Color;

layout(push_constant) uniform Constants
{
    mat4 u_ViewProjection;
    mat4 u_Transform;
} pc;

layout(location = 0) out vec3 v_Position;
layout(location = 1) out vec4 v_Color;

void main()
{
    v_Position = a_Position;
    v_Color = a_Color;
    gl_Position = pc.u_ViewProjection * pc.u_Transform * vec4(a_Position, 1.0);
}