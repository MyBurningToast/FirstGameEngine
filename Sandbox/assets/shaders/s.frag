#version 450

layout(location = 0) in vec3 v_Position;
layout(location = 1) in vec4 v_Color;
layout(location = 2) in vec2 v_TexCoord;

layout(set = 0, binding = 0) uniform sampler2D u_Texture;

layout(location = 0) out vec4 color;

void main()
{
    color = texture(u_Texture, v_TexCoord) * v_Color;
}